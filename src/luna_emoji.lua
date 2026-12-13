-- Full pinyin only. Keep the same short, offline lookup in both Rime hosts.
local icons = {
  maimeng="🥺", wuwu="🥺", sikao="🤔", xin="❤️", ke="🉑",
  biaoqing="😀", xiaorong="😄", weixiaolian="🙂", xiaokule="😂", kuxiao="🥲",
  chaofeng="😏", huaixiao="😏", wuliao="😑", bukaixin="🙁", danxin="😟", jinzhang="😰",
  tousu="😤", qifen="😠", wulian="🤦", tanshou="🤷", tuolian="🤔",
  shengbing="🤒", ganmao="🤧", kouzhao="😷", outu="🤮", exin="🤢",
  yanhuabang="🎇", shuiguo="🍎", yumaoqiu="🏸", bangqiu="⚾", pingpangqiu="🏓",
  zhaoshou="👋", jizhang="🙌", quantou="👊", jushou="🙋", biji="📝", dengpao="💡",
  xiaoji="🐣", xiaoyang="🐑", mao="🐱", gou="🐶", zhu="🐷", long="🐲",
  shengqi="😡", fennu="😠", fanu="😤", nuhuo="😡", qisiwole="😤", baozou="🤬",
  kaixin="😄", gaoxing="😊", kuaile="😄", weixiao="🙂", daxiao="😆", xiaolian="😊",
  haha="😂", hahaha="😂", xiaosi="🤣", xiaosile="🤣", xiaoku="😂", touxiao="🤭",
  haixiu="😳", kelian="🥺", weiqu="🥺", nanguo="😢", shangxin="💔", daku="😭",
  liulei="😢", kule="😭", wuyu="😑", ganga="😅", liuhan="😓",
  fanyan="🙄", fanbaiyan="🙄", yunle="😵", bengkui="😫", leile="😩", kunle="😴",
  shuijiao="😴", wanan="🌙", zaoan="☀️", jingya="😮", jingxi="🤩",
  zhenjing="😱", haipa="😨", jingtan="😲", shikao="🤔", yihuo="🤔", zhoumei="😣",
  tiaopi="😜", tushetou="😜", keai="🥰", baobao="🤗", yongbao="🤗", qinqin="😘",
  aini="❤️", woaini="❤️", aixin="❤️", hongxin="❤️", bixin="🫶",
  xinsui="💔", xindong="💓", xihuan="🥰", huaxin="😍", lianai="💕", xiangni="🥰",
  nihao="👋", zaijian="👋", baibai="👋", huishou="👋", xiexie="🙏", ganxie="🙏",
  baituo="🙏", qidao="🙏", duibuqi="🙏", dianzan="👍", zan="👍", zhenbang="👍",
  taibangle="👍", niubi="👍", lihai="👍", guzhang="👏", zhangsheng="👏",
  woshou="🤝", jiayou="💪", shengli="✌️", jiandaoshou="✌️", haode="👌", meiwenti="👌",
  duigou="✅", chahao="❌", wenhao="❓", gantanhao="❗", jinggao="⚠️", manfen="💯",
  gongxi="🎉", qingzhu="🎉", shengri="🎂", shengrikuaile="🎂", dangao="🎂", liwu="🎁",
  qiqiu="🎈", hongbao="🧧", xinnian="🧧", xinniankuaile="🎆", yanhua="🎆", shengdan="🎄",
  shengdanjie="🎄", wanshengjie="🎃", jiangbei="🏆", huojian="🚀", huoyan="🔥",
  yueliang="🌙", yueya="🌙", xingxing="⭐", xingguang="✨", shanshan="✨", taiyang="☀️",
  qingtian="☀️", yintian="☁️", yunduo="☁️", xiayu="🌧️", yusan="☂️", xiaxue="❄️",
  xuehua="❄️", xueren="⛄", shandian="⚡", caihong="🌈", dahai="🌊", diqiu="🌍",
  meigui="🌹", meiguihua="🌹", xianhua="💐", yinghua="🌸", xiangrikui="🌻", shuye="🍃",
  pingguo="🍎", xigua="🍉", caomei="🍓", xiangjiao="🍌", putao="🍇", taozi="🍑",
  kafei="☕", naicha="🧋", pijiu="🍺", ganbei="🍻", hongjiu="🍷", niunai="🥛",
  hanbao="🍔", pisa="🍕", zhaji="🍗", shutiao="🍟", mifan="🍚",
  miantiao="🍜", huoguo="🍲", jiaozi="🥟", binggan="🍪", bingqilin="🍦", tangguo="🍬",
  xiaomao="🐱", maomi="🐱", miaomiao="🐱", xiaogou="🐶", gougou="🐶", tuzi="🐰",
  xiongmao="🐼", laohu="🐯", xiaozhu="🐷", xiaoxiong="🐻", huli="🦊", xiaoniao="🐦",
  jinyu="🐟", hudie="🦋", mifeng="🐝", julong="🐉", yanjing="👀",
  shouji="📱", diannao="💻", jianpan="⌨️", xiangji="📷", zhaopian="🖼️", naozhong="⏰",
  yinyue="🎵", erji="🎧", youxi="🎮", lanqiu="🏀", zuqiu="⚽", paobu="🏃",
  qiche="🚗", feiji="✈️", huoche="🚆", zixingche="🚲", fangzi="🏠", dingwei="📍",
}

return function(input, env)
  local raw = env.engine.context.input
  local icon = icons[raw] or (raw:find("'", 1, true) and icons[raw:gsub("'", "")])
  local count, start = 0, nil
  for cand in input:iter() do
    if icon then
      if count == 0 then
        -- Never replace a suffix if the user already selected part of the text.
        if cand.start == 0 then start = 0 else icon = nil end
      end
      if cand.text == icon then icon = nil end
      count = count + 1
    end
    yield(cand)
    if icon and count == 4 then
      yield(Candidate("luna_emoji", start, #raw, icon, ""))
      icon = nil
    end
  end
  if icon and start then yield(Candidate("luna_emoji", start, #raw, icon, "")) end
end
