// Build a Windows CUR resource using the installed Aero pointer's native
// sizes, outlines, hand and fingertip. Coordinates are per DPI, in pixels.
const fs = require('fs');
const path = require('path');
const src = fs.readFileSync(path.join(process.env.SystemRoot,'Cursors','aero_link.cur'));
const dst = Buffer.from(src);
const layout = {
  // first x, middle x, ring x, knuckle y, drop of right fingers, repeat shaft row, finger join y
   32: [ 5,  8, 12,  8,  2,  4, 10],
   48: [ 8, 12, 17, 12,  3,  7, 14],
   64: [10, 16, 22, 16,  5,  8, 20],
   96: [15, 24, 34, 24,  8, 12, 30],
  128: [20, 32, 44, 32, 12, 16, 39]
};
if(src.readUInt16LE(2)!==2 || src.readUInt16LE(4)!==5) throw Error('Aero CUR format changed');
for (let i=0; i<5; i++) {
  const entry = 6+i*16, n=src[entry], dib=src.readUInt32LE(entry+12);
  if(!layout[n] || src[entry+1]!==n || src.readUInt32LE(dib)!==40 ||
     src.readUInt16LE(dib+14)!==32 || src.readInt32LE(dib+8)!==2*n)
    throw Error('Unsupported cursor frame');
  const [first,mid,ring,knuckle,drop,shaft,join] = layout[n];
  const stride = Math.ceil(n/32)*4;
  const pixel = (x,y)=>dib+40+4*((n-y-1)*n+x);
  const mask = (x,y)=>dib+40+4*n*n+stride*(n-y-1)+(x>>3);
  function place(x,y,sx,sy) {
    const color = sy<0 ? 0 : src.readUInt32LE(pixel(sx,sy));
    dst.writeUInt32LE(color,pixel(x,y));
    const bit=128>>(x%8);
    if(sy<0 || (src[mask(sx,sy)] & (128>>(sx%8)))) dst[mask(x,y)] |= bit;
    else dst[mask(x,y)] &= ~bit;
  }
  for(let y=0;y<join+drop+2;y++) {
    for(let x=first; x<n; x++) {
      if(x<mid) {
        // Leave the original thumb–palm junction intact.
        if(y>=join+drop-1 && x>=(first+mid)/2) place(x,y,x,y-drop);
        else if(y<join+drop) place(x,y,x,Math.min(shaft,y-knuckle));
      } else if (x<ring && y<join+drop-1) {
        place(x,y,x-mid+first,Math.min(y,shaft));
      } else {
        place(x,y,x,y-drop);
      }
    }
  }
  dst.writeUInt16LE(src.readUInt16LE(entry+4)+mid-first,entry+4);
}
fs.writeFileSync(path.join(__dirname,'AeroMiddle.cur'),dst);
