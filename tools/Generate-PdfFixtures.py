"""Synthetic, public-domain PDFIMPORT fixtures. All coordinates are PDF points."""
from pathlib import Path
from reportlab.pdfgen import canvas
from reportlab.lib.utils import ImageReader
from PIL import Image, ImageDraw
from pypdf import PdfReader, PdfWriter
import io

out = Path(__file__).resolve().parents[1] / 'tests' / 'Fixtures' / 'PdfImport'
out.mkdir(parents=True, exist_ok=True)
im = Image.new('RGB', (600, 400), 'white')
d = ImageDraw.Draw(im)
d.rectangle((40,40,560,360), outline='#246789', width=5)
d.line((80,300,520,100), fill='#b43126', width=6)
d.ellipse((240,140,360,260), outline='#246789', width=4)
d.text((60,60), 'SCAN - synthetic map', fill='black')
buf=io.BytesIO(); im.save(buf, format='PNG'); img=ImageReader(buf)

def base(name):
    c=canvas.Canvas(str(out/name), pagesize=(288,288), invariant=1)
    c.setTitle('BhuSurvey known-geometry PDFIMPORT fixture')
    return c

c=base('vector.pdf')
c.setLineWidth(1); c.line(36,36,180,36)  # exactly 2 paper inches
c.circle(100,120,20,stroke=1,fill=0)
c.rect(36,180,144,54,stroke=1,fill=0)
p=c.beginPath(); p.moveTo(36,72); p.curveTo(70,140,140,30,180,72); c.drawPath(p)
c.setFillColorRGB(.2,.6,.4); c.rect(210,36,42,60,stroke=0,fill=1)
c.setFillColorRGB(0,0,0); c.setFont('Helvetica',12); c.drawString(36,250,'Reference 144 pt = 2 in')
c.save()
c=base('scanned.pdf'); c.drawImage(img,36,72,216,144); c.save()
c=base('mixed.pdf'); c.drawImage(img,144,144,108,72); c.line(36,36,180,36); c.drawString(36,100,'Mixed map'); c.save()
c=base('image-overlap.pdf'); c.line(36,110,250,110); c.drawString(60,110,'Covered text'); c.drawImage(img,36,72,216,144); c.save()
c=base('fill-overlap.pdf'); c.drawString(60,110,'Covered text'); c.setFillColorRGB(.2,.6,.4); c.rect(36,72,216,144,stroke=0,fill=1); c.save()
c=base('multipage.pdf')
c.line(36,36,180,36); c.showPage(); c.setPageSize((360,216)); c.drawImage(img,36,36,216,144); c.showPage(); c.setPageSize((288,288)); c.drawString(36,36,'Third page'); c.save()
c=base('complex.pdf'); c.setFillColorRGB(1,0,0); c.rect(36,36,100,100,fill=1); c.setFillColorRGB(0,0,1); c.setFillAlpha(.5); c.circle(136,136,70,fill=1); c.save()
for angle in (90,180,270):
    writer=PdfWriter(); page=PdfReader(out/'mixed.pdf').pages[0]; page.rotate(angle); writer.add_page(page)
    with open(out/f'rotated-{angle}.pdf','wb') as f: writer.write(f)
writer=PdfWriter(); page=PdfReader(out/'vector.pdf').pages[0]; page.cropbox.lower_left=(24,24); page.cropbox.upper_right=(264,264); writer.add_page(page)
with open(out/'cropped.pdf','wb') as f: writer.write(f)
writer=PdfWriter(); writer.append(out/'vector.pdf'); writer.encrypt('secret')
with open(out/'encrypted.pdf','wb') as f: writer.write(f)
(out/'invalid.pdf').write_bytes(b'%PDF-1.7\nnot a document\n')
print(out)

# Regression: ordinary multiple fills and a nested CAD-like Form are vectors,
# not a reason to replace a drawing with a full-page screenshot.
c=base('vector-multiple-fills.pdf')
c.beginForm('cad_map',0,0,288,288)
c.setLineWidth(.5); c.line(36,36,180,36)
for x in (50,90,130): c.rect(x,100,20,20,stroke=0,fill=1)
c.endForm();c.doForm('cad_map');c.save()

c=base('vector-clipping.pdf')
c.saveState();p=c.beginPath();p.rect(72,72,144,144);c.clipPath(p,stroke=0,fill=0)
c.line(36,144,252,144);c.restoreState();c.line(36,36,180,36)
# Empty clip must not resurrect geometry (a PdfPig default-processor limitation).
c.saveState();p=c.beginPath();p.rect(0,0,1,1);c.clipPath(p,stroke=0,fill=0)
p=c.beginPath();p.rect(10,10,1,1);c.clipPath(p,stroke=0,fill=0);c.line(0,0,288,288);c.restoreState();c.save()

c=base('vector-winding.pdf')
p=c.beginPath();p.rect(36,36,180,180);p.rect(72,72,108,108) # same winding: solid
c.drawPath(p,stroke=0,fill=1,fillMode=1)
c.setFillColorRGB(1,1,1);c.rect(90,90,36,36,stroke=0,fill=1);c.save()

from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
pdfmetrics.registerFont(TTFont('FixtureBarlow',str(out.parents[2]/'src/BhuSurvey.Android/Assets/Barlow-Regular.ttf')))
c=base('embedded-glyphs.pdf');c.setFont('FixtureBarlow',26);c.drawString(36,180,'B0 810');c.line(36,36,180,36);c.save()
