import sys,re,xml.etree.ElementTree as E,glob
ns={'t':'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
for f in sorted(glob.glob(sys.argv[1]+'/*.trx')):
    r=E.parse(f).getroot()
    rs=r.findall('.//t:UnitTestResult',ns)
    bad=[x for x in rs if x.get('outcome')!='Passed']
    print(f.split('/')[-1],len(rs),'results',len(bad),'not passed')
    for x in bad:
        m=x.find('.//t:Message',ns); s=x.find('.//t:StackTrace',ns)
        print('  -',x.get('outcome'),x.get('testName'))
        if m is not None: print('     ',(m.text or '')[:int(sys.argv[2]) if len(sys.argv)>2 else 700].replace('\n','\n      '))
        if s is not None: print('     @',(s.text or '').strip().split('\n')[0][:300])
