// cielo.js <entrada.hdr> <salida.jpg> <exposicion> <grados bajo el horizonte> [giro extra] : centra el sol, revela y guarda la mitad de arriba. Cuenta de donde viene la luz.
const fs=require('fs'),{execFileSync}=require('child_process');
const [,,ent,sal,ex,bajo='9.2',sat='1',tinte='1,1,1']=process.argv;const b=fs.readFileSync(ent);let p=0;const linea=()=>{let s='';while(b[p]!==10)s+=String.fromCharCode(b[p++]);p++;return s};
let l;while((l=linea())!=='');const d=linea().split(' ');const H=+d[1],W=+d[3];const im=new Float32Array(W*H*3);const fila=Buffer.alloc(W*4);
for(let y=0;y<H;y++){p+=4;for(let c=0;c<4;c++)for(let x=0;x<W;){const n=b[p++];if(n>128){const v=b[p++];for(let k=0;k<n-128;k++)fila[c*W+x++]=v}else for(let k=0;k<n;k++)fila[c*W+x++]=b[p++]}
 for(let x=0;x<W;x++){const e=fila[3*W+x];const f=e?Math.pow(2,e-136):0;const i=(y*W+x)*3;im[i]=fila[x]*f;im[i+1]=fila[W+x]*f;im[i+2]=fila[2*W+x]*f}}
// el sol: lo mas claro; la luz del cielo por alturas
let mx=0,sx=0,sy=0;for(let y=0;y<H/2;y++)for(let x=0;x<W;x++){const i=(y*W+x)*3;const v=im[i]+im[i+1]+im[i+2];if(v>mx){mx=v;sx=x;sy=y}}
const med=(y0,y1,sinSol)=>{const s=[0,0,0];let n=0;for(let y=Math.floor(y0*H);y<y1*H;y+=4)for(let x=0;x<W;x+=4){let dx=Math.abs(x-sx);dx=Math.min(dx,W-dx);if(sinSol&&dx<W*.05&&Math.abs(y-sy)<H*.06)continue;const w=Math.sin(Math.PI*(y+.5)/H),i=(y*W+x)*3;for(let c=0;c<3;c++)s[c]+=im[i+c]*w;n+=w}return s.map(v=>+(v/n).toFixed(3))};
let sol=[0,0,0];for(let y=Math.max(0,sy-40);y<sy+40;y++)for(let x=sx-40;x<sx+40;x++){const xx=(x+W)%W,i=(y*W+xx)*3;const w=Math.sin(Math.PI*(y+.5)/H)*(2*Math.PI/W)*(Math.PI/H);if(im[i]+im[i+1]+im[i+2]>mx*.02)for(let c=0;c<3;c++)sol[c]+=im[i+c]*w}
console.log(sal.split(/[\\/]/).pop(),W+'x'+H,'sol a',(90-180*sy/H).toFixed(1)+' grados; fuerza',sol.map(v=>v.toFixed(2)).join(' '),'cielo alto',med(0,.3,1).join(' '),'cielo bajo',med(.38,.5,1).join(' '),'suelo',med(.55,1).join(' '));
const E=+ex,S=+sat,T=tinte.split(',').map(Number),h2=1024,w2=4096,out=Buffer.alloc(w2*h2*3);const B=+bajo;
const curva=c=>{c=Math.max(0,c);return (c*(2.51*c+.03))/(c*(2.43*c+.59)+.14)};
for(let y=0;y<h2;y++){const alt=90-(90+B)*(y+.5)/h2;const fy=(90-alt)/180*H-.5;const y0=Math.max(0,Math.floor(fy)),y1=Math.min(H-1,y0+1),t=fy-y0;for(let x=0;x<w2;x++){const X=(x+sx-w2/2+2*W)%W;const o=(y*w2+x)*3;const c=[0,1,2].map(k=>(im[(y0*W+X)*3+k]*(1-t)+im[(y1*W+X)*3+k]*t)*E*T[k]);const g=.3*c[0]+.59*c[1]+.11*c[2];for(let k=0;k<3;k++){const v=Math.min(1,curva(g+(c[k]-g)*S));out[o+k]=Math.round(255*(v<=.0031308?12.92*v:1.055*Math.pow(v,1/2.4)-.055))}}}
execFileSync('ffmpeg',['-v','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s',w2+'x'+h2,'-i','-','-q:v','2',sal],{input:out});
