"""A 40px, eight-frame magistrate. Shared player animation is read from the title atlas."""
from pathlib import Path
from PIL import Image,ImageDraw
sheet=Image.new('RGBA',(320,44))
for i in range(8):
 d=ImageDraw.Draw(sheet)
 off=40*i
 def b(c,x,y,r,h):
  d.rectangle((off+x,y,off+r,h),'#'+c)
 def p(c,points):
  d.polygon([(x+off,y) for x,y in points],'#'+c)
 dark='0b0d21';blue='1e2546';high='39416b';red='a12037';fire='ff6041';gold='ef9845'
 # ceremonial robes
 b(dark,10,36,30,43)
 p(dark,[(10,23),(29,23),(36,39),(29,37),(30,42),(9,42),(10,37),(3,39)])
 p(blue,[(12,24),(26,24),(29,40),(11,40)])
 for s in [0,1]:
  def a(x):return x if not s else 39-x
  p(red,[(a(11),25),(a(16),27),(a(10),36),(a(5),37)])
  p('55213a',[(a(14),29),(a(11),40),(a(8),39)])
  for x,y in [(8,32),(9,31),(7,34),(12,38),(14,34)]:
   b(gold,a(x),y,a(x),y)
  p(gold,[(a(12),26),(a(14),25),(a(20),33),(a(20),35)])
 b(red,13,35,27,36);b(gold,18,34,22,37);b('f8d281',19,35,21,36)
 # face and collar
 b(dark,8,12,31,23);b(blue,9,14,30,22);b(dark,11,15,29,22)
 b(red,10,23,30,25);b('df4638',13,23,28,23)
 b('651730',14,26,26,26)
 for x in [16,25]:
  h=0 if i==3 else 3
  b('b52239',x-1,17,x+2,18+h);b(fire,x,18,x+1,18+h)
  b('ffdd8c' if i>=4 else 'ff9c5d',x,18,x+1,18+(h//2))
 # hat, official seal, beads
 b(dark,11,2,28,10);b(blue,12,3,27,9);b(high,13,3,14,7);b(red,12,8,27,9)
 b(dark,3,10,36,14);b(blue,5,10,34,12);b(high,7,10,31,10);b('6d364b',5,13,34,13)
 b(gold,19,6,21,10);b(gold,18,7,22,9);b('ffe5a4',20,7,20,8)
 for x in [6,33]:
  delta=[0,1,1,0,-1,-1,0,0][i]
  b('592439',x,14,x,23)
  for y in [15,18,21,24]:
   q=x+(delta if y>=21 else 0)
   b(gold,q,y,q+1,y+1)
  b(red,x+delta,26,x+delta+1,29)
sheet.save(Path(__file__).resolve().parents[2]/'Assets/AfterRiver/Resources/FirstShift/Magistrate.png')
