# Every .mp3 under Web/*/audio again as a script beside it, for Web/audio_files.js:  python3 Tools/audio/as_scripts.py
import base64, glob, os
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','Web')
for f in sorted(glob.glob(R+'/*/audio/*.mp3')):
    p=os.path.normpath(f).split(os.sep); k=p[-3]+'/'+p[-1][:-4]; open(f[:-4]+'.js','w').write('(window.SND9=window.SND9||{})["%s"]="%s";\n'%(k,base64.b64encode(open(f,'rb').read()).decode()))
