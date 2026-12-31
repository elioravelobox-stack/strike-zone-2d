// Limpia las huellas y arañazos de la foto de nieve: donde los hay, pone otro trozo de la misma foto.
// node nieve.js <carpeta con snow_02_*_1k.jpg> <foto de color original>   Deja snow_limpia_*_1k.jpg en la misma carpeta.
const {execFileSync}=require('child_process'),path=require('path'),L=1024,[,,dir,color]=process.argv;
const lee=f=>execFileSync('ffmpeg',['-v','error','-i',f,'-vf',`scale=${L}:${L}`,'-f','rawvideo','-pix_fmt','rgb24','-'],{maxBuffer:1<<28});
const guarda=(f,d)=>execFileSync('ffmpeg',['-v','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s',`${L}x${L}`,'-i','-','-q:v','2','-pix_fmt','yuvj444p',f],{input:d,maxBuffer:1<<28});
const M=v=>(v+L*4)%L;
function borra(a,r){for(const paso of [1,L])for(let vez=0;vez<2;vez++){const b=new Float32Array(L*L);for(let i=0;i<L;i++){const en=k=>paso===1?i*L+M(k):M(k)*L+i;let s=0;for(let k=-r;k<=r;k++)s+=a[en(k)];for(let k=0;k<L;k++){b[en(k)]=s/(2*r+1);s+=a[en(k+r+1)]-a[en(k-r)];}}a=b;}return a;}
const canal=(d,c)=>Float32Array.from({length:L*L},(_,i)=>d[i*3+c]);
const f={diff:lee(color),ao:lee(path.join(dir,'snow_02_ao_1k.jpg')),nor_gl:lee(path.join(dir,'snow_02_nor_gl_1k.jpg'))};
// Cuánto se nota la marca en cada punto: lo oscuro de la foto y lo torcido del relieve, ya sin el grano.
const g=borra(canal(f.diff,1),5),lejos=borra(canal(f.diff,1),110),nx=borra(canal(f.nor_gl,0),4),ny=borra(canal(f.nor_gl,1),4);
const med=a=>a.reduce((x,y)=>x+y)/a.length,mx=med(nx),my=med(ny);let m=new Float32Array(L*L);for(let i=0;i<L*L;i++){const t=Math.max(0,Math.abs(g[i]-lejos[i])-2.2)/3.5+Math.max(0,Math.hypot(nx[i]-mx,ny[i]-my)-7)/9;m[i]=Math.min(1,t);}
// Se ensancha para que no quede el borde.
{const b=borra(m,9);for(let i=0;i<L*L;i++)m[i]=Math.min(1,b[i]*7);m=borra(m,7);}
// Ondas suaves que deja el viento: se repiten sin costura y no están en todas partes.
const az=(()=>{let s=7;return()=>(s=(s*16807)%2147483647)/2147483647})();
const mancha=n=>{const o=[];for(let a=-n;a<=n;a++)for(let b=0;b<=n;b++)if(a||b)o.push([a,b,az()*6.283,1/Math.hypot(a,b)]);const e=Math.sqrt(o.reduce((s,q)=>s+q[3]*q[3]/2,0));return(u,v)=>o.reduce((s,q)=>s+q[3]*Math.sin(6.2832*(q[0]*u+q[1]*v)+q[2]),0)/e};
const tuerce=mancha(3),donde=mancha(2),alto=new Float32Array(L*L);
{const c=64,t1=[],t2=[];for(let i=0;i<c*c;i++){t1.push(tuerce(i%c/c,(i/c|0)/c));t2.push(donde(i%c/c,(i/c|0)/c));}
 const lin=(a,x,y)=>{const X=x*c/L,Y=y*c/L,i=X|0,j=Y|0,p=X-i,q=Y-j,A=(i,j)=>a[(j%c)*c+i%c];return(A(i,j)*(1-p)+A(i+1,j)*p)*(1-q)+(A(i,j+1)*(1-p)+A(i+1,j+1)*p)*q};
 for(let y=0;y<L;y++)for(let x=0;x<L;x++){const w=lin(t1,x,y),e=Math.min(1,Math.max(0,.45+.55*lin(t2,x,y))),s=Math.sin(6.2832*(11*y/L+4*x/L+.3*w));alto[y*L+x]=e*(s+.28*Math.cos(2*6.2832*(11*y/L+4*x/L+.3*w)))*2.1+w*3.2;}}
console.log('marcado',(m.reduce((a,b)=>a+b)/L/L).toFixed(3));
const saltos=[[0,0],[391,277],[-233,419],[517,-151],[149,-367],[-431,-89],[283,613],[-97,211],[619,331],[71,-503]];
const inclina=(x,y)=>[alto[y*L+M(x-1)]-alto[y*L+M(x+1)],alto[M(y+1)*L+x]-alto[M(y-1)*L+x]];
for(const k in f){const d=f[k],o=Buffer.alloc(d.length);const medias=[0,1,2].map(c=>borra(canal(d,c),40));const gen=[0,1,2].map(c=>{let s=0;for(let i=c;i<d.length;i+=3)s+=d[i];return s/L/L});let falta=0;
 for(let y=0;y<L;y++)for(let x=0;x<L;x++){const i=y*L+x;let q=1;const s=[0,0,0];for(const [a,b] of saltos){const j=M(y+b)*L+M(x+a),w=q*(1-m[j]);for(let c=0;c<3;c++)s[c]+=w*(d[j*3+c]-medias[c][j]);q-=w;if(q<.01)break;}falta+=q;const onda=k==='nor_gl'?[...inclina(x,y).map(v=>v*55),0]:k==='diff'?[0,0,0].fill(alto[i]*.9):[0,0,0];for(let c=0;c<3;c++)o[i*3+c]=Math.max(0,Math.min(255,Math.round(gen[c]+s[c]/(1-q||1)+(k==='nor_gl'?0:(medias[c][i]-gen[c])*.25)+onda[c])));}
 console.log(k,'sin tapar',(falta/L/L).toFixed(4),gen.map(v=>v.toFixed(0)).join(','));guarda(path.join(dir,`snow_limpia_${k}_1k.jpg`),o);}
