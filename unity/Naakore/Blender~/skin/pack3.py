# 体の色・マットの絵を JPG＋形（白黒PNG）にして軽くする
import cv2,os
from PIL import Image
N='/home/claude/wappaca/mute-code/unity/Naakore/Resources/Naakore/';C=N+'Cards/'
def pk(src,name,q=90,alpha=True):
  im=cv2.imread(src,-1);cv2.imwrite(C+'x.jpg',im[...,:3],[1,q,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444,cv2.IMWRITE_JPEG_OPTIMIZE,1]);os.replace(C+'x.jpg',C+name+'.bytes')
  if alpha:Image.fromarray(im[...,3]).save(C+'x.png',optimize=True);os.replace(C+'x.png',C+name+'_a.bytes')
  os.remove(src);print(name,os.path.getsize(C+name+'.bytes')//1024,os.path.getsize(C+name+'_a.bytes')//1024 if alpha else '')
for c in('navy','red','green','purple','sky','gold'):pk(N+f'Chr/chr_{c}.png','body_'+c)
pk(N+'Art3D/mat_chars.png','mat_chars');pk(N+'Art3D/mat_chars2.png','mat_chars2')
for t in('pink','sky'):pk(N+f'Art3D/table_{t}.png','table_'+t,90,False)
