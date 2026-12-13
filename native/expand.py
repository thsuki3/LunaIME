"""Build a deterministic append-only supplement from local source snapshots."""
from pathlib import Path
from hashlib import sha256
import re,json,collections
base=Path(__file__).resolve().parent
def source(name,digest):
    b=(base/'tools'/name).read_bytes()
    assert sha256(b).hexdigest().upper()==digest
    return b
original=source('beta1.dict.yaml','006D7FE2EA83CD84F99D486F02CB6D9489A616A333C715646B65BBCEF0D0D1E7')
ext=source('ext.yaml','08AE8F6C5A2C1A5A4413559AAD22ACCC4ABFE40A5079B94E79319E04A36DD094')
areas=json.loads(source('areas2.json','C80FB1FA1A2E6E53B987C17549328BEDEBADEB62AD34CDC3E928E4D1E3B09B28'))
def entries(b):
    for line in b.decode().splitlines():
        row=line.split('\t')
        if len(row)==3 and row[2].isdigit():yield row[0],row[1],int(row[2])
known=set()
readings={}
for word,code,wt in entries(original):
    known.add((word,code))
    if word not in readings or readings[word][1]<wt:readings[word]=(code,wt)
extras={}
def add(w,c,n,kind):
    assert len(w)==len(c.split()) and re.fullmatch('[a-z]+( [a-z]+)*',c),(w,c)
    if (w,c) not in known and w not in extras:extras[w]=(c,n,kind)
for row in (base/'modern.tsv').read_text('utf-8-sig').splitlines():
    if row:
        w,c=row.split(' ',1)
        add(w,c,1200 if len(w)>2 else 180,'hand')
places={w for sub in areas.values() for w in sub.values() if re.fullmatch('[一-鿿]{2,14}',w)}
suffix='机场 车站 南站 北站 西站 东站 高铁站 地铁站 火车站 客运站 中心站 广场 大道 公园 景区 名胜区 开发区 新区 产业园 科技园 市政府 街道 高新区 商圈 风景区 博物馆 步行街 立交桥 商业街 高速公路 交通枢纽 码头 大桥 自治县 自治区 自治州 自贸区'.split()
modern='互联网 网络 社交 视频 直播 用户 客户端 服务器 手机 游戏 软件 硬件 平台 数据 智能 人工智能 模型 计算机 编程 代码 技术 机器人 系统 电子 数字 信息 科技 微信 支付宝 电商 外卖 网购 购物 快递 物流 消费 经济 市场 产业 就业 职场 办公 社保 医保 住房 医疗 教育 考试 学校 大学 校园 考研 研究生 学生 生活 健身 运动 旅游 旅行 交通 出行 高铁 地铁 机场 公交 汽车 充电 新能源 社区 政务 城市 商业 美食 咖啡 奶茶 宠物 文化 艺术 电影 音乐 摄影 设计 数码 品牌 游戏 动漫 电竞 体验 分享 推荐 会员 服务 中心 安全 管理 行业 运营 工作 交流 购物 保险 银行 贷款 房价 房贷 环保 新媒体 经济 发展 环境 防控 建设 建筑 养老 家庭 电动 快递 直播 注册 下载 客服 售后 退款 应用 设备 自媒体 流量 运营商 赛事 旅游 新闻 购物 直播 外卖 网络'.split()
pattern=re.compile('|'.join(sorted(set(modern))))
for w,c,_ in entries(ext):
    if w in readings or w in extras or not re.fullmatch('[一-鿿]{3,12}',w) or len(c.split())!=len(w) or not re.fullmatch('[a-z]+( [a-z]+)*',c):continue
    if w in places:add(w,c,260,'area')
    elif w.endswith(tuple(suffix)):add(w,c,100,'landmark')
    elif pattern.search(w) and not re.search(r"^(一个|一些|我的|你的|他的|她的|我们的|这个|那个|这些|那些|如果|我们|你们|他们|我想|我在|你在|我去|怎么|什么|为什么|有没有|可以|这是|那是|是不是|现在|很多|每个|所有|一般|今天|感觉)|[的了吗呢吧呀啊哦着]$|博彩|色情|赌博|代开票",w):add(w,c,75,'modern')
overrides={'中牟':'zhong mu','长':'chang','朝阳':'chao yang','长乐':'chang le','六安':'lu an','东莞':'dong guan','重庆':'chong qing','乐清':'yue qing','单':'shan','解':'xie','柏':'bai','台':'tai','新区':'xin qu','地区':'di qu','区':'qu','县':'xian','镇':'zhen','市':'shi','街道':'jie dao','藏族':'zang zu','阿':'a','都':'du','行唐':'xing tang','长治':'chang zhi','西藏':'xi zang','曾都':'zeng du','乐':'le','铅山':'yan shan','大城':'dai cheng','蚌埠':'beng bu','洪洞':'hong tong','蓟州':'ji zhou','调兵山':'diao bing shan','林芝':'lin zhi','万柏林':'wan bai lin','朝天':'chao tian','长子':'zhang zi','柏乡':'bai xiang','长汀':'chang ting','东阿':'dong e','尉犁':'yu li','尉氏':'wei shi','乾':'qian','句容':'ju rong','茄子河':'qie zi he','神农架':'shen nong jia','东西湖':'dong xi hu','黄陂':'huang pi','陂':'pi','大埔':'da bu','番禺':'pan yu','武都':'wu du','都江堰':'du jiang yan','新都':'xin du','郫都':'pi du','上党':'shang dang','东莞':'dong guan','台州':'tai zhou','宿州':'su zhou','宿迁':'su qian','金华':'jin hua','华州':'hua zhou','临夏':'lin xia'}
def reading(w):
    out=[]
    while w:
        for i in range(len(w),0,-1):
            part=w[:i]
            pron=overrides.get(part) or readings.get(part,('',0))[0]
            if pron and len(pron.split())==i:
                out.append(pron);w=w[i:];break
        else:return ''
    return ' '.join(out)
for w in sorted(places-readings.keys()-extras.keys()):
    if '區' in w:continue
    c=reading(w)
    if c:add(w,c,235,'area')
print('added',len(extras),collections.Counter(x[2] for x in extras.values()))
print('area gap',sorted(places-readings.keys()-extras.keys())[:30])
rows=''.join(f'{w}\t{c}\t{n}\n' for w,(c,n,kind) in sorted(extras.items()))
assert original.endswith(b'\n')
(base/'out'/'extra-preview.tsv').write_text(rows,encoding='utf8')
beta2=original+b'# Luna Beta 2 supplement\n'+rows.encode()
assert sha256(beta2).hexdigest()=='6e390775cb65df47b68ba78ac0558c1dc0d1cdcac56d08e88478d0fd20639567'
existing=set(readings)|set(extras)
new={}
def supplement(w,c,kind,weight):
    if w in existing or w in new:return
    if len(c.split())!=len(w) or not re.fullmatch('[a-z]+( [a-z]+)*',c):return
    if not all((ch,py) in known for ch,py in zip(w,c.split())):return
    new[w]=(c,weight,kind)
for line in (base/'everyday.tsv').read_text('utf-8-sig').splitlines():
    if not line: continue
    w,c=line.split(' ',1)
    assert len(w)==len(c.split()),w
    supplement(w,c,'hand',420 if len(w)>3 else 165)
    if w not in existing:assert w in new,w
categories={
    'chat':'你 我 觉得 一下 朋友 真的 喜欢 知道 没有 可以 一起 应该 今天 昨天 明天 现在 刚刚 刚才 可能 感觉 什么时候 为什么 怎么 需要 时候 谢谢 理解 觉得 确实 时间 不用 没事 方便 愿意 开心 快乐 意思 注意 想要 希望 记得 下次 麻烦 感谢 认识 联系 见面 关系 情绪 幸福 不错 最近 回去 回来 下班 休息 早上 中午 下午 晚上 周末 心情 安排 回家 自己 大家 其实 有没有 如果 不好意思 不知道 这样 这么 不太 还是 比较',
    'work':'文件 文档 表格 操作 任务 项目 模块 配置 管理员 会议 办理 材料 照片 图片 笔记 邮件 计划 方案 账号 权限 账户 申请 提交 合作 合同 订单 付款 收款 财务 报销 发票 成本 预算 行政 部门 单位 公司 团队 销售 人员 培训 企业 客户 产品 业务 品质 提供 反馈 进度 确认 处理 支持 设计 咨询 资源 调整 提醒 完成 准备 沟通 目标 通知 部署 测试 接口 输入 输出 功能 安装 版本 连接 电脑 按钮 密码 代码 日志 终端 本地 缓存 键盘 内存 运行 错误 修复 解决 程序 计算 线上 线下 目录 保存 备份 状态 开发 程序员 浏览器 网页 显示 操作 打开 关闭 设备 屏幕 快捷键 电源 音频 电池 相机 鼠标 耳机 音响',
    'health':'医院 健康 门诊 医生 检查 体检 心理 皮肤 血压 血糖 血脂 血管 眼睛 手术 检测 疫苗 饮食 营养 睡眠 症状 医师 诊断 预约 随访 急诊 护理 过敏 医院 医药 治疗 药物 临床 感染 疾病 患者 儿童 牙齿 口腔 康复 保险 报告 处方 药店 儿科 体重 情绪 休假',
    'school':'课程 作业 学习 老师 同学 班级 家长 孩子 课堂 论文 研究 毕业 专业 学院 小学 初中 中学 高中 数学 语文 英语 物理 化学 生物 历史 地理 课本 教材 高考 中考 招生 复习 备考 简历 考点 知识 实习 科研 学历 学期 面试 教师 教学 图书 阅读 成绩 学术 报名 笔试 录取 培养 训练 学科 体育 体育馆 博士 硕士 图书馆 大专 义务 留学',
    'travel':'出发 车票 车次 车厢 飞机 航班 航空 城际 乘客 乘车 自驾 道路 火车 汽车站 车站 铁路 公路 地点 位置 距离 线路 港口 高速 大巴 出租车 住宿 景点 景色 景观 风景 景区 旅客 酒店 民宿 车位 停车 签证 攻略 徒步 露营 户外 露天 出口 换乘 出租 城区 商场 广场 商店 便利店 街区 体育场 古镇 古城 古街 老街 大街 海滩 海边 方向 路口 天气 降雨 降雪 气温 台风 暴雨 高温 多云 晴天',
    'daily':'吃饭 午饭 晚饭 晚餐 早餐 午餐 餐厅 美味 火锅 串串 水果 蛋糕 面包 烧烤 奶油 面条 米饭 鸡肉 牛肉 羊肉 猪肉 海鲜 饮料 食物 食品 果汁 小吃 甜品 蔬菜 米粉 咖啡 牛奶 餐饮 茶叶 冰箱 洗衣 充电器 花园 小区 租房 房屋 维修 装修 装饰 家具 厨房 房间 房子 地址 房租 房产 家居 儿子 女儿 结婚 婚礼 婚姻 生日 纪念 节日 春节 假期 假日 周年 过年 礼物 衣服 鞋子 服装 穿搭 皮肤 护肤 护理 购物 会员 评价 价格 搭配 优惠 地址 收货 打包 优惠券 下单 商家 商户 快递员 物流 取件 取货 购买 包裹 猫咪 狗狗',
    'hobbies':'爱好 观看 电视剧 影视 综艺 剧情 观众 角色 作品 演员 明星 喜剧 纪录片 动画 小说 故事 漫画 专辑 演唱会 演出 歌曲 歌手 旋律 演奏 钢琴 吉他 绘画 画面 字体 剪辑 拍照 电影 剧本 导演 录制 文字 文章 内容 分享 粉丝 评论 关注 发布 创作 表情 动态 足球 篮球 跑步 乒乓球 羽毛球 网球 骑行 游泳 马拉松 俱乐部 比赛 球员 球队 联赛 决赛 冠军 球迷 进球 赛季 训练 排名',
}
topic=[(k,re.compile('|'.join(sorted(set(v.split()),key=len,reverse=True)))) for k,v in categories.items()]
exclude=re.compile(r'百家乐|六合彩|老虎机|百家乐|赌球|棋牌|真人娱乐|博彩|赌博|赌场|投注|彩票|娱乐城|网赌|下注|开户送|女优|伦理电影|成人影片|成人片|毛片|一夜情|色情|无码|成人视频|裸体|裸体照|性爱|性爱片|裸照|去你|你爸|妈的|傻子|你妹|死你|你个|你大爷|尼玛|我操|你他妈|你丫|我靠|老子|傻比|你傻|他妈|约会网站|包夜|加群|免费领取|免费发布|广告投放|上门服务|联系我吧|代开票|色情|做爱|性爱|约炮|嫖娼|傻逼|他妈的|你妈|傻屌|黄片|裸聊|强奸|操你|去死|垃圾广告|点击进入|加微信|私聊我|https|[的地得和在把从是对向将与及但而或了着之让给就有又很再都能要也不没被个于来去一这那还到才为比更所最]$')
for w,c,_ in entries(ext):
    if w in existing or w in new or not re.fullmatch('[一-鿿]{3,9}',w) or exclude.search(w):continue
    if len(set(w))<=1 or (len(w)>4 and re.search(r'(.)\1\1',w)):continue
    for kind,rx in topic:
        if rx.search(w):
            if kind=='chat':
                if len(w)>7 or re.search(r'^[但而就的及或也了与把是]|^(一个|一些|很多|一堆|这样一个|每个|所有|这种|那个|这回|这些|只有一个|任何一个)',w):break
                if rx.findall(w) in (['我'],['你'],['时间'],['关系'],['自己'],['时候']) and not re.search(r'^(你|我)(好|先|来|帮|等|看|吃|听|问|去|发|要|说|想|懂|在|别|给|到|记|忙|找|走|接|打|试|再|会|觉得|确定|没|知道|能|可以|把|需要|直接|还|应该)',w):continue
            supplement(w,c,kind,45 if len(w)==3 else 70)
            break
print('Beta 3 additions',len(new),collections.Counter(v[2] for v in new.values()))
delta=''.join(f'{w}\t{p}\t{wt}\n' for w,(p,wt,category) in sorted(new.items()))
(base/'out'/'beta3.tsv').write_text(delta,encoding='utf8')
(base/'profile'/'luna_local.dict.yaml').write_bytes(beta2+b'# Luna Beta 3 supplement\n'+delta.encode())


