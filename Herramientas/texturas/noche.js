// noche.js <clarens.hdr> <salida.jpg> : el mismo cielo de verdad, de noche: luna detrás de las nubes, estrellas en los claros y luces de un pueblo en los cerros.
const fs=require('fs'),{execFileSync}=require('child_process');const b=fs.readFileSync(process.argv[2]);let p=0;const linea=()=>{let s='';while(b[p]!==10)s+=String.fromCharCode(b[p++]);p++;return s};
let l;while((l=linea())!=='');const d=linea().split(' ');const H=+d[1],W=+d[3];const im=new Float32Array(W*H*3);const fila=Buffer.alloc(W*4);
for(let y=0;y<H;y++){p+=4;for(let c=0;c<4;c++)for(let x=0;x<W;){const n=b[p++];if(n>128){const v=b[p++];for(let k=0;k<n-128;k++)fila[c*W+x++]=v}else for(let k=0;k<n;k++)fila[c*W+x++]=b[p++]}
 for(let x=0;x<W;x++){const e=fila[3*W+x];const f=e?Math.pow(2,e-136):0;const i=(y*W+x)*3;im[i]=fila[x]*f;im[i+1]=fila[W+x]*f;im[i+2]=fila[2*W+x]*f}}
let mx=0,sx=0;for(let y=0;y<H/2;y++)for(let x=0;x<W;x++){const i=(y*W+x)*3;const v=im[i]+im[i+1]+im[i+2];if(v>mx){mx=v;sx=x}}
sx=(sx+Math.round(W*.13))%W; // un claro junto a la nube, para que se asome la luna
let sem=7;const R=()=>{sem=(sem*1103515245+12345)&0x7fffffff;return sem/0x7fffffff};
const w=4096,h=1024,B=9.17,out=new Float32Array(w*h*3);const rad=Math.PI/180;const mL=48.3*rad;const luna=[0,Math.sin(mL),Math.cos(mL)];
const alturaDe=y=>90-(90+B)*(y+.5)/h;const cielo=new Float32Array(w*h);
for(let y=0;y<h;y++){const alt=alturaDe(y);const fy=(90-alt)/180*H-.5;const y0=Math.max(0,Math.floor(fy)),y1=Math.min(H-1,y0+1),t=fy-y0;const ch=Math.cos(alt*rad),sh=Math.sin(alt*rad);
 for(let x=0;x<w;x++){const X=(x+sx-w/2+2*W)%W;const c=[0,1,2].map(k=>im[(y0*W+X)*3+k]*(1-t)+im[(y1*W+X)*3+k]*t);const g=(x/w-.5)*2*Math.PI;const dir=[Math.sin(g)*ch,sh,Math.cos(g)*ch];
  const cosA=dir[1]*luna[1]+dir[2]*luna[2],ang=Math.acos(Math.min(1,Math.max(-1,cosA)));const lum=Math.min(4,.3*c[0]+.59*c[1]+.11*c[2]);const azul=Math.max(0,Math.min(1,(c[2]/Math.max(c[0],1e-4)-1.25)/1.1));
  const nube=1-azul;const cerca=.35+1.5*Math.exp(-ang*1.7)+2.2*Math.exp(-ang*6);let r,gr,bl;const i=(y*w+x)*3;
  // la foto de dia, a oscuras: las nubes guardan su bulto y se encienden cerca de la luna
  const n=Math.pow(lum,1.25)*.021*cerca*nube;const f=.010+.012*Math.exp(-Math.max(0,alt)/14);
  r=n*.80+f*.45;gr=n*.93+f*.66;bl=n*1.22+f*1.5;
  // resplandor calido de la ciudad en lo bajo de las nubes
  const calor=Math.exp(-Math.max(0,alt)/7)*(.5+.5*Math.sin(g*1.5+1))*.05*(.4+nube);r+=calor*1.0;gr+=calor*.58;bl+=calor*.28;
  const halo=.16*Math.exp(-ang*14)+.03*Math.exp(-ang*3.5);r+=halo*.8;gr+=halo*.9;bl+=halo*1.15;
  if(ang<.021){const s=Math.min(1,(.021-ang)/.0016);const mancha=.82+.18*Math.sin(g*380)*Math.sin(alt*9);r=r*(1-s)+2.2*mancha*s;gr=gr*(1-s)+2.15*mancha*s;bl=bl*(1-s)+1.95*mancha*s}
  cielo[y*w+x]=nube;out[i]=r;out[i+1]=gr;out[i+2]=bl}}
const punto=(x,y,rad2,c,f)=>{for(let j=-6;j<=6;j++)for(let k=-9;k<=9;k++){const X=(Math.round(x)+k+w)%w,Y=Math.round(y)+j;if(Y<0||Y>=h)continue;const d2=((Math.round(x)+k-x)/1.0)**2+(Math.round(y)+j-y)**2;const v=f*Math.exp(-d2/(2*rad2*rad2));const i=(Y*w+X)*3;for(let q=0;q<3;q++)out[i+q]+=v*c[q]}};
// estrellas, solo en los claros
for(let n=0;n<1500;n++){const alt=Math.asin(R())/rad;if(alt<9)continue;const y=(90-alt)/(90+B)*h,x=R()*w;if(cielo[Math.floor(y)*w+Math.floor(x)]>.35)continue;const f=.05+.55*Math.pow(R(),7);punto(x,y,.55,R()<.3?[1,.86,.7]:[.85,.93,1.1],f)}
// los cerros: donde acaba el cielo en cada columna
const borde=new Int32Array(w);const yh=Math.floor((90-0)/(90+B)*h);
for(let x=0;x<w;x++){let y=Math.floor((90-7)/(90+B)*h);for(;y<h;y++){const alt=alturaDe(y);const fy=Math.round((90-alt)/180*H-.5);const X=(x+sx-w/2+2*W)%W;const i=(Math.min(H-1,fy)*W+X)*3;const s=im[i]+im[i+1]+im[i+2];if(s<1.15||im[i+2]<im[i]*1.02)break}borde[x]=Math.min(y,yh-4)}
const liso=new Float32Array(w);for(let x=0;x<w;x++){const v=[];for(let k=-14;k<=14;k++)v.push(borde[(x+k+w)%w]);v.sort((a,b)=>a-b);liso[x]=v[14]}
for(let x=0;x<w;x++)for(let y=Math.floor(liso[x]);y<h;y++){const i=(y*w+x)*3;const a=Math.min(1,(y-liso[x]+1)/2);const X=(x+sx-w/2+2*W)%W;const fy=Math.min(H-1,Math.round((90-alturaDe(y))/180*H-.5));const j=(fy*W+X)*3;const t=(im[j]+im[j+1]+im[j+2])/3*.012;const c=[t*.8+.006,t*.95+.008,t*1.2+.014];for(let q=0;q<3;q++)out[i+q]=out[i+q]*(1-a)+c[q]*a}
// pueblos: racimos de luces en las laderas y una linea de farolas junto al agua
const cal=[[1,.62,.28],[1,.74,.42],[1,.85,.62],[.8,.92,1],[1,.5,.2]];
for(let r=0;r<34;r++){const cx=R()*w,an=60+R()*210,cu=40+R()*190,al=.25+R()*.75;for(let n=0;n<cu;n++){const x=(cx+(R()+R()+R()-1.5)*an+w)%w;const y0=liso[Math.floor(x)]+3,y1=yh+16;if(y1-y0<6)continue;const y=y1-(y1-y0)*Math.pow(R(),1.6)*al;punto(x,y,.5+.35*R(),cal[Math.floor(R()*5)],.08+.75*Math.pow(R(),3))}}
for(let x=0;x<w;x+=7+R()*9)punto(x,yh+15+R()*3,.7,cal[Math.floor(R()*3)],.25+.8*Math.pow(R(),2));
for(let n=0;n<9;n++){const x=R()*w,y=liso[Math.floor(x)]-1;punto(x,y,.8,[1,.1,.06],.9)}
const o=Buffer.alloc(w*h*3);const curva=c=>(c*(2.51*c+.03))/(c*(2.43*c+.59)+.14);for(let i=0;i<w*h*3;i++){const v=Math.min(1,Math.max(0,curva(out[i]*1.6+.004)));o[i]=Math.round(255*(v<=.0031308?12.92*v:1.055*Math.pow(v,1/2.4)-.055))}
execFileSync('ffmpeg',['-v','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s',w+'x'+h,'-i','-','-q:v','2',process.argv[3]],{input:o});
