"""Developer-only integration check. Uses a fresh temporary Rime user directory."""
import ctypes as c, tempfile, shutil, sys, os
from pathlib import Path
base = Path(__file__).resolve().parent
root = Path(sys.argv[1]) if len(sys.argv)>1 else Path(r"C:\Program Files\Rime\weasel-0.17.4")
I, P, S = c.c_int,c.c_void_p,c.c_char_p
class Traits(c.Structure):
    _fields_=list(zip('size shared user name code ver app modules level logs prebuilt staging'.split(),[I,S,S,P,P,P,S,P,I,S,P,P]))
class Item(c.Structure):
    _fields_=[('text',S),('comment',S),('reserved',P)]
class Context(c.Structure):
    _fields_=list(zip('size pad length cursor start end preedit pagesize page last highlight count items keys preview labels'.split(),[I]*6+[S]+[I]*5+[c.POINTER(Item),P,P,P]))
with tempfile.TemporaryDirectory(dir=base/'out') as temp:
    user=Path(temp)/'profile'
    shutil.copytree(base/'profile',user)
    dll=c.CDLL(str(root/'rime.dll'))
    t=Traits(c.sizeof(Traits)-4,str(root/'data').encode(),str(user).encode(),None,None,None,b'rime.luna',None,2,b'')
    dll.RimeSetup(c.byref(t))
    dll.RimeInitialize(c.byref(t))
    if dll.RimeStartMaintenance(1): dll.RimeJoinMaintenanceThread()
    assert dll.RimeDeployConfigFile(b'weasel.yaml',b'config_version')
    print('index size',sum(p.stat().st_size for p in user.rglob('*') if p.is_file()))
    for fn in ['default.yaml','weasel.yaml','luna_local.schema.yaml']:
        text=(user/'build'/fn).read_text('utf-8')
        for line in text.splitlines():
            if any(p in line for p in ['schema: luna_local','candidate_spacing: 26','display_tray_icon: false','luna_traditional','luna_emoji','luna-zh','luna-en','reset: ','s2t.json']):print(line[:100])
    import subprocess
    subprocess.run([base/"out"/"Lifecycle.exe",base,user],check=True)
    dll.RimeCreateSession.restype=P
    sid=P(dll.RimeCreateSession())
    try:
        assert sid and dll.RimeSelectSchema(sid,b'luna_local')
        def candidates(keys):
            dll.RimeClearComposition(sid)
            for key in keys.encode(): dll.RimeProcessKey(sid,key,0)
            ctx=Context(c.sizeof(Context)-4)
            assert dll.RimeGetContext(sid,c.byref(ctx))
            try: return [ctx.items[i].text.decode() for i in range(ctx.count)]
            finally: dll.RimeFreeContext(c.byref(ctx))
        failed=[]
        new_words={line.split('\t')[0] for line in (user/'luna_local.dict.yaml').read_text('utf8').split('# Luna Beta 3 supplement\n',1)[1].splitlines()}
        missing=[]
        manual=[line.split(' ',1) for line in (base/'everyday.tsv').read_text('utf-8-sig').splitlines() if line]
        for w,reading in manual:
            if w not in new_words: continue
            items=candidates(reading.replace(' ',''))
            if not items or items[0]!=w: missing.append((w,items[:2]))
        print('Manual matches:',sum(w in new_words for w,reading in manual)-len(missing),'exceptions:',missing[:10])
        assert sum(w in new_words for w,reading in manual)==167
        failed.extend(w for w,items in missing if w!='代收点' or w not in items)
        for keys,expected,index in [('banwei','班味',0),('yiduluanhui','已读乱回',0),('xinzhishengchanli','新质生产力',0),('zhinengti','智能体',0),('shenzhenbeizhan','深圳北站',0),('chengdudongzhan','成都东站',0),('zhongmuxian','中牟县',0),('luanshi','六安市',0),('jiaru','假如',0),('li','里',0),('buquan','补全',0),('tin','挺',0),('zhonfhuarmghg','中华人民共和国',0),('shuangxiangbenfu','双向奔赴',0),('babailifenhuixiazhi','八百里分麾下炙',0),('danshaoxianrenruliangrenzheer','但少闲人如两人者耳',0),('shengqi','😡',4),('maimeng','🥺',4),('wuwu','🥺',4),('sikao','🤔',4),('xin','❤️',4),('ke','🉑',4)]:
            items=candidates(keys)
            print(keys,items)
            if keys=='li': assert len(items)==5 and items.count('里')==1
            if keys in ('banwei','luanshi'):
                if expected not in items[:5]: failed.append(keys)
            elif items[index:index+1]!=[expected]: failed.append(keys)
        dll.RimeSetOption(sid,b'luna_traditional',1)
        assert candidates('shurufa')[0]=='輸入法'
        assert not failed, failed
    finally:
        dll.RimeDestroySession(sid)
        dll.RimeFinalize()










