// Musgo y hierba rastrera para cubrir piedras: de la foto del suelo de la selva se quita la tierra, tapándola con trozos verdes de la misma foto.
// node musgo.js <brown_mud_leaves_01_diff_1k.jpg> <musgo.jpg>
const {execFileSync}=require('child_process'),L=1024,[,,de,a]=process.argv,M=v=>(v+L*4)%L;
const d=execFileSync('ffmpeg',['-v','error','-i',de,'-vf',`scale=${L}:${L}`,'-f','rawvideo','-pix_fmt','rgb24','-'],{maxBuffer:1<<28});
function borra(a,r){for(const paso of [1,L]){const b=new Float32Array(L*L);for(let i=0;i<L;i++){const en=k=>paso===1?i*L+M(k):M(k)*L+i;let s=0;for(let k=-r;k<=r;k++)s+=a[en(k)];for(let k=0;k<L;k++){b[en(k)]=s/(2*r+1);s+=a[en(k+r+1)]-a[en(k-r)];}}a=b;}return a;}
// Lo verde que es cada punto con lo de alrededor: más de 0, planta; menos, tierra.
const fino=borra(Float32Array.from({length:L*L},(_,i)=>d[i*3+1]-d[i*3]*1.02+3),2),ancho=borra(fino,9),v=fino.map((f,i)=>f*.6+ancho[i]*.7);
const saltos=[[0,0]];let s=11;const az=()=>(s=(s*16807)%2147483647)/2147483647;while(saltos.length<40)saltos.push([az()*L|0,az()*L|0]);
// Manchas grandes, secas unas y frescas otras, y bultos con su luz de lado. Se repiten sin costura.
function mancha(de,a,n){const o=[];for(let i=0;i<n;i++){const g=az()*6.283,r=de+az()*(a-de);o.push([Math.round(Math.cos(g)*r),Math.round(Math.sin(g)*r),az()*6.283]);}
 const c=256,r=new Float32Array(c*c);for(let y=0;y<c;y++)for(let x=0;x<c;x++){let q=0;for(const [p,k,f] of o)q+=Math.sin(6.2832*(p*x+k*y)/c+f);r[y*c+x]=q/Math.sqrt(n/2);}
 return(x,y)=>{const X=(x+4*L)%L/4,Y=(y+4*L)%L/4,i=X|0,j=Y|0,p=X-i,q=Y-j,A=(i,j)=>r[(j%c)*c+i%c];return(A(i,j)*(1-p)+A(i+1,j)*p)*(1-q)+(A(i,j+1)*(1-p)+A(i+1,j+1)*p)*q};}
const seco=mancha(1,4,9),fresco=mancha(2,6,12),bulto=mancha(8,30,46);
const o=Buffer.alloc(d.length);let peor=0;
const lin=c=>Math.pow(c/255,2.2),gam=c=>Math.max(0,Math.min(255,Math.round(255*Math.pow(c,1/2.2))));
for(let y=0;y<L;y++)for(let x=0;x<L;x++){let q=0,m=-1e9;for(const [p,r] of saltos){const j=M(y+r)*L+M(x+p),w=v[j]-m;if(w>0){m=v[j];q=j;}if(m>9)break;}
 if(m<4)peor++;const c=[0,1,2].map(k=>lin(d[q*3+k])),g=c[0]*.3+c[1]*.59+c[2]*.11;
 // Más apagado y oscuro que la planta de la foto, con algo de contraste entre hojas.
 const e=Math.max(0,Math.min(1,seco(x,y)*.5+.1)),h=Math.max(0,Math.min(1,fresco(x,y)*.5)),luz=1+.3*(bulto(x+7,y+7)-bulto(x-7,y-7))+.16*bulto(x,y);
 const t=g*(.55+1.6*Math.min(g,.35))*Math.max(.35,luz);[.86+.3*e-.12*h,1+.02*e+.03*h,.62+.06*e].forEach((tinte,k)=>o[(y*L+x)*3+k]=gam((t+(c[k]*(t/g)-t)*.62)*tinte*1.15));}
console.log('tierra que queda',(peor/L/L).toFixed(4));
execFileSync('ffmpeg',['-v','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s',`${L}x${L}`,'-i','-','-vf','scale=512:512:flags=area','-q:v','2','-pix_fmt','yuvj444p',a],{input:o,maxBuffer:1<<28});
