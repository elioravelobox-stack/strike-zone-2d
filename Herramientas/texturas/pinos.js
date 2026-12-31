// pinos.js <salida.png> : ramas de abeto con nieve, dos árboles enteros para lo lejano y matas secas. 1024x1024 con transparencia.
const {execFileSync}=require('child_process');let sem=11;const R=(a=0,b=1)=>{sem=(Math.imul(sem,1103515245)+12345)>>>0;return a+(b-a)*((sem>>>8)&0xffff)/65535};
const W=1024,SS=2,w=W*SS;const C=new Float32Array(w*w*3),A=new Float32Array(w*w);
const linea=(x0,y0,x1,y1,g0,g1,c0,c1,f=1)=>{const L=Math.hypot(x1-x0,y1-y0),n=Math.max(1,Math.ceil(L*1.3));for(let i=0;i<=n;i++){const t=i/n,x=x0+(x1-x0)*t,y=y0+(y1-y0)*t,g=g0+(g1-g0)*t,q=Math.ceil(g);
 for(let j=-q;j<=q;j++)for(let k=-q;k<=q;k++){const X=Math.round(x)+k,Y=Math.round(y)+j;if(X<caja[0]||Y<caja[1]||X>=caja[2]||Y>=caja[3]||X>=w||Y>=w)continue;const d=Math.hypot(X-x,Y-y);const a=Math.min(1,Math.max(0,g-d+.5))*f;if(a<=0)continue;const o=Y*w+X;for(let c=0;c<3;c++)C[o*3+c]=C[o*3+c]*(1-a)+(c0[c]+(c1[c]-c0[c])*t)*a;A[o]=A[o]+(1-A[o])*a}}};
let caja=[0,0,1e9,1e9];const mez=(a,b,t)=>a.map((v,i)=>v+(b[i]-v)*t);const M=(a,k)=>a.map(v=>v*k);
// manchas grandes y seguidas: la nieve se queda a rodales, no repartida como sal
const az=(i,j)=>{const s=Math.sin(i*127.1+j*311.7)*43758.5453;return s-Math.floor(s)};const ruido=(x,y)=>{const i=Math.floor(x),j=Math.floor(y),f=x-i,g=y-j,u=f*f*(3-2*f),v=g*g*(3-2*g);return (az(i,j)*(1-u)+az(i+1,j)*u)*(1-v)+(az(i,j+1)*(1-u)+az(i+1,j+1)*u)*v};
const rodal=(x,y,e)=>.62*ruido(x/e,y/e)+.38*ruido(x/e*2.3+7,y/e*2.3+3);
const verde=()=>mez([.020,.036,.028],[.058,.082,.056],R()),nieve=()=>M([.80,.86,.95],R(.86,1.08)),palo=[.12,.085,.06];
// una ramita con sus agujas; blanco: cuánta nieve lleva encima
function ramita(x,y,ang,L,blanco,g=1){const n=Math.ceil(L/2.1);let a=ang;let px=x,py=y;const pts=[[x,y,a]];for(let i=0;i<n;i++){a+=R(-.05,.05);px+=Math.cos(a)*L/n;py+=Math.sin(a)*L/n;pts.push([px,py,a])}
 for(let i=1;i<pts.length;i++)linea(pts[i-1][0],pts[i-1][1],pts[i][0],pts[i][1],1.3*g,1.1*g,palo,palo);
 for(let k=0;k<3;k++)for(let i=1;i<pts.length;i++){const t=i/pts.length;const l=(15+7*R())*g*(1-.45*t);for(const s of[-1,1]){const b=pts[i][2]+s*R(.55,1.05);const c=verde();linea(pts[i][0],pts[i][1],pts[i][0]+Math.cos(b)*l,pts[i][1]+Math.sin(b)*l,1.15*g,.55*g,M(c,.6),M(c,1.5),.95)}}
 if(blanco>0){for(let i=1;i<pts.length;i++){const cu=blanco-rodal(pts[i][0],pts[i][1],46)+R(-.09,.09);if(cu<0)continue;const r=(1.5+Math.min(1,cu*5)*(2.6+2.2*R()))*g*(1-.3*i/pts.length);const [X,Y,b]=pts[i];const s=R(-1,1)*3.2*g;const x=X-Math.sin(b)*s,y=Y+Math.cos(b)*s;const n0=nieve(),so=M([.50,.60,.76],R(.8,1.05));linea(x+1.4,y+1.8,x+1.4+Math.cos(b)*r,y+1.8+Math.sin(b)*r,r,r*.7,so,so,.8);linea(x,y,x+Math.cos(b)*r,y+Math.sin(b)*r,r*.86,r*.6,n0,M(n0,.96),.94)}}}
// rama entera vista desde arriba: nace abajo en el centro y crece hacia arriba. caja en puntos de 1024
function rama(cx,cy,an,al,blanco){const X=cx*SS,Y=(cy+al)*SS,H=al*SS*.97,N=an*SS*.5;linea(X,Y,X,Y-H,5,1.5,palo,palo);
 const n=17;for(let i=n;i>=0;i--){const t=(i+.4)/(n+1);const y=Y-H*t;const l=N*Math.pow(1-t,.75)*(1.04-.25*Math.exp(-t*14))*R(.86,1);for(const s of[-1,1]){const a=-Math.PI/2+s*(1.02-.35*t+R(-.07,.07));const x1=X+Math.cos(a)*l;const largo=l/Math.max(.6,Math.abs(Math.cos(a)));ramita(X,y,a,Math.min(largo,H*.42),blanco);
  const m=Math.floor(largo/46);for(let k=1;k<=m;k++){const q=k/(m+1);for(const z of[-1,1])ramita(X+Math.cos(a)*largo*q,y+Math.sin(a)*largo*q,a+z*R(.5,.8),largo*(1-q)*.5+10,blanco*.9,.85)}}}
 ramita(X,Y-H*.86,-Math.PI/2,H*.14,blanco)}
// árbol entero de frente, para lo que está lejos
function arbol(cx,cy,an,al,blanco){const X=cx*SS,Y=(cy+al)*SS,H=al*SS*.985,N=an*SS*.5;linea(X,Y,X,Y-H*.95,7,1.2,palo,palo);
 // copa: ramas sueltas de dentro hacia fuera, cada una cae y lleva su nieve encima
 const perfil=t=>N*.96*Math.pow(1-t,.86)*(.86+.14*Math.sin(t*70))+5;const total=3400;for(let i=0;i<total;i++){const fondo=i/total;let t;do t=.05+.94*Math.pow(R(),1.25);while(R()>.25+perfil(t)/N);
  const u=R(-1,1),l=perfil(t);const L=(26+34*(1-t))*R(.7,1.2);const x0=X+u*Math.max(0,l-L*.75*Math.abs(u)),y0=Y-H*t-L*.35*(1-Math.abs(u));const a=Math.PI/2-u*(1.02+R(-.18,.18))+R(-.2,.2);
  const luz=(.42+.75*fondo)*(.8+.3*(1-Math.abs(u)*.4));const m=Math.ceil(L/4);let x=x0,y=y0,b=a-Math.sign(u)*-.35;for(let q=0;q<=m;q++){const v=q/m;b+=(Math.PI/2-b)*.03;const nx=x+Math.cos(b)*L/m,ny=y+Math.sin(b)*L/m;const c=M(verde(),luz);for(const s of[-1,1]){const d=b+s*R(.5,1);linea(x,y,x+Math.cos(d)*R(8,14)*(1.1-v*.5),y+Math.sin(d)*R(8,14)*(1.1-v*.5),1.7,.7,M(c,.75),M(c,1.35),.97)}
   x=nx;y=ny}
  const cu=blanco-rodal(x0,y0*1.5,58)+.13*Math.sin(t*70+1.2)+R(-.12,.12);if(cu>0&&R()<.35+.6*fondo){let sx=x0+Math.cos(a)*L*.15,sy=y0+Math.sin(a)*L*.15;const k=Math.ceil(L*.7/4),nv=M(nieve(),.62+.38*fondo),so=M(nv,.66);for(let q=0;q<k;q++){const r=(R(1.6,3.2)+Math.min(1,cu*4)*2.6)*(1-.45*q/k);linea(sx,sy+2,sx,sy+2,r,r,so,so,.7);linea(sx-1,sy,sx+1,sy,r*.85,r*.7,nv,nv,.92);sx+=Math.cos(a)*4+R(-1,1);sy+=Math.sin(a)*3.4}}}}
// mata seca que asoma de la nieve
function mata(cx,cy,an,al){for(let i=0;i<120;i++){const X=(cx+R(-.16,.16)*an)*SS,Y=(cy+al)*SS;const a=-Math.PI/2+R(-.75,.75),L=al*SS*R(.45,.97);const c=mez([.30,.21,.11],[.52,.42,.27],R());let x=X,y=Y,b=a;const n=9;for(let k=0;k<n;k++){const x2=x+Math.cos(b)*L/n,y2=y+Math.sin(b)*L/n;linea(x,y,x2,y2,1.6-.12*k,1.5-.12*k,M(c,.6+.06*k),M(c,.66+.06*k));b+=(b+Math.PI/2)*.09+R(-.05,.05);x=x2;y=y2}if(R()<.5)linea(x,y,x+Math.cos(b)*12,y+Math.sin(b)*12,3.2,1.2,M(c,1.2),M(c,1.35));if(R()<.25)linea(x,y,x+3,y,3,2,nieve(),nieve())}}
const en=(x,y,an,al,hacer)=>{caja=[(x+2)*SS,(y+2)*SS,(x+an-2)*SS,(y+al-2)*SS];hacer(x+an/2,y+4,an-10,al-8)};
en(0,0,256,512,(a,b,c,d)=>rama(a,b,c,d,.55));en(256,0,256,512,(a,b,c,d)=>rama(a,b,c,d,.38));en(0,512,256,512,(a,b,c,d)=>rama(a,b,c,d,.7));en(256,512,256,512,(a,b,c,d)=>mata(a,b,c,d));en(512,0,256,1024,(a,b,c,d)=>arbol(a,b,c,d,.6));en(768,0,256,1024,(a,b,c,d)=>arbol(a,b,c,d,.44));
// bajar a la mitad y extender el color por debajo de lo transparente, para que no salga un borde negro
const c2=new Float32Array(W*W*3),a2=new Float32Array(W*W);for(let y=0;y<W;y++)for(let x=0;x<W;x++){let sa=0;const s=[0,0,0];for(let k=0;k<4;k++){const o=(y*2+(k>>1))*w+x*2+(k&1);sa+=A[o];for(let c=0;c<3;c++)s[c]+=C[o*3+c]*A[o]}const i=y*W+x;a2[i]=sa/4;for(let c=0;c<3;c++)c2[i*3+c]=sa>.001?s[c]/sa:-1}
let falta=1;for(let v=0;v<24&&falta;v++){falta=0;const b=c2.slice();for(let y=0;y<W;y++)for(let x=0;x<W;x++){const i=y*W+x;if(b[i*3]>=0)continue;const s=[0,0,0];let n=0;for(const[dx,dy]of[[1,0],[-1,0],[0,1],[0,-1]]){const X=x+dx,Y=y+dy;if(X<0||Y<0||X>=W||Y>=W)continue;const j=(Y*W+X)*3;if(b[j]<0)continue;n++;for(let c=0;c<3;c++)s[c]+=b[j+c]}if(n){for(let c=0;c<3;c++)c2[i*3+c]=s[c]/n}else falta=1}}
const o=Buffer.alloc(W*W*4);for(let i=0;i<W*W;i++){for(let c=0;c<3;c++){const v=Math.min(1,Math.max(0,c2[i*3+c]<0?.08:c2[i*3+c]));o[i*4+c]=Math.round(255*(v<=.0031308?12.92*v:1.055*Math.pow(v,1/2.4)-.055))}o[i*4+3]=Math.round(255*Math.min(1,a2[i]*1.15))}
execFileSync('ffmpeg',['-v','error','-y','-f','rawvideo','-pix_fmt','rgba','-s',W+'x'+W,'-i','-',process.argv[2]],{input:o});
