"""Build original pixel scenery and an animation sheet for the first shift."""
from PIL import Image, ImageDraw
from pathlib import Path
import random,math
out=Path(__file__).resolve().parents[2]/'Assets/AfterRiver/Resources/FirstShift'
rng=random.Random(722)
def canvas(w,h):
 global im,d
 im=Image.new('RGBA',(w,h))
 d=ImageDraw.Draw(im)
def p(c,*v):d.polygon(v,'#'+c)
def b(c,*v):d.rectangle(v,'#'+c)
def l(c,*v):d.line(v,'#'+c)
def e(c,*v):d.ellipse(v,'#'+c)
def dot(c,x,y):d.point((x,y),'#'+c)
def fade(c1,c2,t):
 return ''.join('%02x'%round(int(c1[i:i+2],16)*(1-t)+int(c2[i:i+2],16)*t) for i in [0,2,4])
outline='100f26'
gold='ffbc6b'
light='fff0b1'
sea='61ebdf'
def head(young,j):
 canvas(112,124)
 blink=j==3 or j==7
 talk=j>=4
 sway=[0,1,2,1,0,1,2,1][j]
 # trailing dark hair and fluttering ties
 p(outline,26,51,79,48,80,73,88,95,91,107,20,103,14,109,22,84)
 p('253055',27,54,44,65,25,95,15,100,23,85)
 for k in [0,9]:
  p('b23446' if not young else '138798',29,57+k,12,61+k+sway,1,55+k+2*sway,8,65+k+2*sway,20,68+k,33,64+k)
  l(gold,16,62+k+sway,31,59+k)
 # shoulders, collars and embroidery
 ink='17344b' if young else '2e1c39'
 coat='257684' if young else '8f2840'
 fold='41b4af' if young else 'd74642'
 p(outline,0,123,5,104,15,98,35,90,35,81,72,81,75,90,100,100,110,123)
 p(ink,1,123,8,105,36,91,42,83,68,83,77,94,99,102,107,123)
 p(coat,6,123,9,106,23,98,44,91,47,123)
 p(fold,9,107,35,94,41,95,27,102,15,119,16,108)
 p(coat,70,92,95,102,106,123,80,123)
 p(fold,75,95,95,103,103,120,93,108)
 p(outline,19,123,23,107,24,116,29,98,42,87,69,87,90,100,94,123)
 p('284265',22,123,31,100,47,89,62,89,87,101,89,123)
 p('1a203c',22,123,41,97,59,107,73,97,89,123)
 p('bc6658',44,73,71,74,69,93,61,105,44,93)
 p('f09c75',51,86,69,86,62,101,56,95)
 p('ad9c9e',39,84,59,101,72,86,78,92,57,119,34,93)
 p('fff1ce',39,85,61,102,72,86,74,91,61,108,36,89)
 p('457084',31,94,38,89,64,110,58,119)
 p('10152c',27,99,33,93,61,119,77,92,83,96,70,123,49,123)
 l(gold,30,98,56,123);l(gold,79,97,65,123)
 for x,y in [(35,112),(42,119),(77,115),(84,108)]:
  l('c89462',x-3,y,x,y-3,x+3,y,x,y+3,x-3,y)
 # cheeks and ear
 p(outline,30,45,71,33,81,48,80,72,74,83,63,91,54,90,35,77,28,68)
 p('cc6a5c',31,47,71,37,79,49,78,71,73,82,63,89,55,88,37,75,33,66)
 p('ffc08b',39,45,73,40,78,57,77,71,72,81,63,88,55,85,42,72)
 p('ffdaad',47,57,72,54,77,61,75,74,68,83,63,86,55,82,45,72)
 p('ec8d71',26,62,33,61,40,68,38,76,31,74,27,70)
 l('ad4b50',30,65,34,66,36,70,33,71)
 b('ed9179',45,71,51,72);b('ed977b',72,70,76,71)
 l('cf6753',65,68,67,72,64,73)
 l('fff0c3',64,67,64,70)
 for x,w in [(46,12),(68,8)]:
  y=63 if young else 65
  if blink:l('3b1f32',x-1,y+1,x+3,y+3,x+w,y+1)
  else:
   h=7 if young else 4
   b('ffe6ca',x,y,x+w,y+h)
   b('1b1b36',x+w-6,y,x+w-1,y+h)
   b('268998' if young else 'b4462e',x+w-5,y+h-2,x+w-2,y+h)
   b(sea if young else gold,x+w-4,y+h-1,x+w-3,y+h)
   b('ffffff',x+w-5,y+1,x+w-4,y+2)
   l(outline,x-2,y-2,x+1,y-1,x+w-2,y-1,x+w,y)
   l(outline,x-2,y-1,x+1,y,x+w,y)
   l('924450',x+2,y+h+1,x+5,y+h+1)
  yy=56 if young else 59
  l('392039',x-2,yy+1,x+3,yy,x+w,yy+(0 if young else 3))
  l('392039',x,yy+2,x+4,yy+1,x+w,yy+(1 if young else 4))
 if talk:
  h=[2,4,1,2][j-4]
  b('722d3a',58,77,66,77+h)
  b('f58071',60,77+h,64,77+h)
  if h>2:b('fff4db',59,77,65,77)
 else:l('913946',57,77,62,78 if young else 77,66,77)
 l('e98a6d',61,81,64,81)
 # hair
 p('10132c',22,44,29,31,67,29,79,40,83,57,79,64,71,48,57,55,49,59,38,63,40,78,33,62,28,60,26,72)
 p('25345a',25,48,38,35,71,40,55,49,41,51,32,60,29,54,26,62)
 p('38547a',27,46,41,42,51,45,35,48,31,55)
 p('11152f',37,54,54,47,44,65,42,77,39+sway,83,40,68,37,62)
 l('45597a',39,62,41,65,40,74)
 if young:
  e(outline,14,12,50,43);e('283756',16,14,47,40)
  p('385b7a',17,25,24,16,36,16,26,19,19,28)
  l('6ba3ab',19,22,24,17,28,17)
  p('12203b',16,30,31,20,56,22,69,29,82,37,85,49,81,57,68,47,58,59,60,50,47,56,35,53,29,64,23,61)
  p('334267',24,32,40,23,58,26,66,33,43,30,29,41)
  p('32496a',58,43,70,33,80,39,83,50,75,44,77,51,68,43,62,54)
  p('436082',23,43,45,38,56,43,41,49,37,55,33,50,25,56)
  p('17989b',19,40,33,33,57,31,73,34,79,38,54,36,33,39,22,47)
  l(sea,20,40,33,33,57,31,73,34)
  l(gold,23,44,38,38,53,36)
  for x in [24,36]:
   p('e58441',x-4,34,x,29,x+4,34,x,39);b(light,x-1,33,x+1,35)
  l(gold,34,75,34+sway,87)
  p(sea,32+sway,84,34+sway,81,36+sway,84,34+sway,90)
 else:
  # gat
  p(outline,27,38,33,8,40,5,65,5,73,9,80,38)
  p('233353',30,37,35,10,43,7,64,7,71,10,76,36)
  p('334a6e',32,33,36,11,43,9,39,31)
  p('151833',50,32,51,9,71,11,75,32)
  b('86283c',31,28,76,37);b('d75640',33,29,46,34)
  l(gold,32,28,75,28)
  p(outline,1,44,14,39,32,34,76,32,106,38,111,42,109,46,79,51,33,54,4,50)
  p('344d72',2,44,15,39,34,35,77,33,105,39,109,42,58,43,11,48)
  p('1c294a',30,42,44,35,75,34,102,40,54,42)
  l('537595',8,42,31,36,43,35);l('9c5262',5,49,33,52,79,49,107,45)
  l(gold,6,47,32,49,80,46,110,42)
  p('b35a35',57,34,62,28,67,34,62,40)
  b(light,61,31,63,36)
  for side,x in [(-1,22),(1,86)]:
   l('d79355',x,49,x+side*sway,79,x-side*4,93)
   for i in range(8):
    y=52+i*5
    u=x+side*round(math.sin(i*.5)*sway)
    b('143455',u-2,y-2,u+2,y+2)
    b(sea if i%3 else gold,u-1,y-1,u+1,y+1)
    dot('fffbe3',u-1,y-1)
   p('bf3443',x-1,90,x+2,90,x+3+sway,102,x-2+sway,100)
 # robe clasp
 e('632d33',42,107,55,120);e(gold,43,108,54,119);e('144158',45,110,52,117);e(sea,46,111,50,115)
 return im
sheet=Image.new('RGBA',(896,248))
for row in range(2):
 for j in range(8):
  frame=head(row,j)
  if row:frame=frame.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
  sheet.paste(frame,(112*j,124*row))
sheet.save(out/'Messengers.png')
canvas(320,180)
for y in range(180):
 c=fade('0d1231','824862',min(1,y/98)) if y<104 else fade('285274','081c36',(y-104)/76)
 l(c,0,y,319,y)
for _ in range(158):
 x=rng.randrange(320);y=rng.randrange(68)
 dot(rng.choice(['7e6f99','ebc9a6','a08eaa']),x,y)
for r in range(50,22,-1):
 e(fade('37264d','da806e',((50-r)/30)**2),174-r,43-r,174+r,43+r)
e('ffbf86',152,21,196,65)
e('ffe5af',153,22,195,63)
e('fff2cd',155,22,194,58)
for x,y,w in [(140,50,26),(180,31,44),(134,54,37),(178,35,31),(153,59,70),(49,44,50),(232,60,48)]:
 l('db817c',x,y,x+w,y);l('9f586d',x+w//3,y+2,x+w+6,y+2)
for j,col in enumerate(['493756','312d50','1a2848','0e1a33']):
 points=[(0,109)]
 for i in range(17):
  x=i*20
  y=int(52+j*12+rng.randrange(-17,8)+26*math.exp(-((x-162)/65)**2))
  points.append((x,y))
 points.append((319,109))
 d.polygon(points,'#'+col)
 for a,z in zip(points[1:-1],points[2:-1]):
  for x in range(a[0],z[0]):
   y=round(a[1]+(z[1]-a[1])*(x-a[0])/20)
   h=rng.randrange(2,6+j*2)
   p(col,x-2,y+2,x,y-h,x+2,y+3)
for y in range(104,180):
 l(fade('26496a','08152d',(y-104)/76),0,y,319,y)
 for _ in range(7):
  x=rng.randrange(320)
  l(rng.choice(['213454','122342','30506b']),x,y,x+rng.randrange(1,13),y)
 for _ in range(2):
  x=int(rng.gauss(169,9+(y-105)*.25))
  l(rng.choice(['eb9b7e','9c626a','d07460']),x,y,x+rng.randrange(1,9),y)
def roof(x,y,w,h):
 for s in [-1,1]:
  p('0b132d',x,y-h,x+s*int(w*.48),y-h,x+s*int(w*.8),y-3,x+s*w,y-7,x+s*(w-4),y-1,x+s*int(w*.73),y+3,x,y+3)
  l('5894a2',x,y-h,x+s*int(w*.48),y-h,x+s*int(w*.8),y-3,x+s*w,y-7)
  for k in range(0,w*2//3,3):
   l('20304d',x+s*k*2//3,y-h+2,x+s*k,y)
  l('3d6976',x,y,x+s*int(w*.73),y,x+s*(w-1),y-5)
  l('bc5750',x,y+3,x+s*int(w*.72),y+3)
  l(gold,x+s*(w-1),y-8,x+s*(w-1),y-7)
def gate(x,y):
 b('271427',x-26,y-29,x+26,y)
 b('ff9951',x-14,y-21,x+14,y)
 for j in range(13):b(fade('dc4a28','fff1a0',j/12),x-12+j,y-20,x+12-j,y)
 for i in [-24,-15,15,24]:
  b('973540',x+i-2,y-25,x+i+2,y)
  l('ff9942',x+i-1,y-20,x+i-1,y-3)
  b('1e243c',x+i-3,y-4,x+i+3,y)
 b('792e35',x-22,y-39,x+22,y-24)
 for k in range(-20,21,4):b('f99d50',x+k,y-37,x+k+1,y-31)
 roof(x,y-26,42,9);roof(x,y-39,34,10)
 b(outline,x-7,y-25,x+7,y-20)
 for k in [-4,0,4]: b(gold,x+k-1,y-24,x+k,y-22)
for i in range(20):
 x=22+i*14
 b('14132d',x-8,93,x+9,104)
 b('984342',x-6,98,x+6,99)
 b('ef8f48',x,97,x+1,101)
 roof(x,94,16,6)
gate(169,104)
for s in [-1,1]:
 for i in range(7):
  x=169+s*(15+i*3)
  l('68334b',x,104+i*2,169+s*58,108+i*3)
  l('feaa56',x,104+i*2,x+s*3,104+i*2)
for i in range(40):
 x=rng.choice([rng.randrange(55),rng.randrange(263,323)])
 y=rng.randrange(105,134)
 e('0b172a',x-19,y-7,x+18,y+1)
for x,y in [(87,90),(248,96),(255,83),(78,91),(281,72)]:
 l('ac5042',x,y-8,x,y+5)
 b('da4937',x-2,y-2,x+2,y+3);b('ffe392',x-1,y-1,x+1,y+2)
im.save(out/'MoonGate.png')
canvas(80,32)
p('0c1026',0,15,10,20,59,19,79,12,66,27,17,29)
l('b36650',0,15,13,20,62,18,79,12);l('804151',12,22,61,21,75,16)
l(gold,45,19,63,18,75,14)
b('191328',22,4,24,20);l(gold,23,5,39,3);l('7c4b4b',22,6,39,4)
b('9e353c',31,6,39,15);b('ff8137',32,7,38,14);b(light,33,8,37,13)
b('121426',45,10,53,18);b('152140',45,4,53,9);b('050f24',40,8,58,9)
l('4c93aa',42,8,55,8);l('da6247',44,13,53,11)
l('100e20',49,12,69,27);l('c97e66',11,29,45,29);l('f9b467',25,31,39,31)
im.save(out/'Skiff.png')
