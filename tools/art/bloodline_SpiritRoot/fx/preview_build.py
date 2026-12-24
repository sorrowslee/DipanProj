import base64,json
b=lambda f:'data:image/'+('jpeg' if f.endswith('jpg') else 'png')+';base64,'+base64.b64encode(open(f,'rb').read()).decode()
A=dict(floor=b('floor.jpg'),hand=b('hand.jpg'),data=b('data.png'),df=b('df_attack.png'),di=b('df_idle.png'),js=b('js_idle.png'))
s=open('src.html').read().replace('/*ASSETS*/null',json.dumps(A)).replace('/*CONTOUR*/null',open('contour.json').read())
open('雷電巨掌_預覽.html','w').write(s);print(len(s)//1024,'KB')
