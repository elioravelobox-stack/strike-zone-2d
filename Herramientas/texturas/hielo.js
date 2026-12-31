// hielo.js <salida.jpg> <relieve.jpg> : hielo de lago con grietas blancas, burbujas y escarcha. Se repite sin costuras.
const {execFileSync}=require('child_process');let sem=5;const R=(a=0,b=1)=>{sem=(Math.imul(sem,1103515245)+12345)>>>0;return a+(b-a)*((sem>>>8)&0xffff)/65535};
const W=1024,m=x=>((x%W)+W)%W;const T=[];for(let i=0;i<4096;i++)T.push(R());
const val=(x,y,n)=>{const X=x/W*n,Y=y/W*n,a=Math.floor(X),b=Math.floor(Y),f=t=>t*t*(3-2*t),u=f(X-a),v=f(Y-b);const h=(i,j)=>T[(((i%n+n)%n)*57+((j%n+n)%n)*131+n*17)&4095];return (h(a,b)*(1-u)+h(a+1,b)*u)*(1-v)+(h(a,b+1)*(1-u)+h(a+1,b+1)*u)*v};
const fr=(x,y,n)=>{let s=0,f=.5;for(let k=0;k<6;k++){s+=val(x+k*77,y+k*31,n)*f;n*=2;f*=.5}return s};
const G=new Float32Array(W*W),H=new Float32Array(W*W);// blanco de grieta, hendidura
const pinta=(x,y,g,f,h)=>{const q=Math.ceil(g*3);for(let j=-q;j<=q;j++)for(let k=-q;k<=q;k++){const X=m(Math.round(x)+k),Y=m(Math.round(y)+j);const d=Math.hypot(Math.round(x)+k-x,Math.round(y)+j-y);const v=Math.exp(-d*d/(2*g*g));const o=Y*W+X;G[o]=Math.max(G[o],v*f);if(h)H[o]=Math.max(H[o],Math.exp(-d*d/2)*h)}};
const grieta=(x,y,a,L,g,f,hijos)=>{const n=L/1.2;for(let i=0;i<n;i++){const t=i/n;a+=R(-.055,.055);if(R()<.012)a+=R(-.6,.6);x+=Math.cos(a)*1.2;y+=Math.sin(a)*1.2;const gg=g*(1-.7*t);pinta(x,y,Math.max(.6,gg),f*(1-.5*t)*R(.7,1),gg>1?.9:.4);if(gg>1.1&&R()<.14)pinta(x+R(-9,9),y+R(-9,9),R(2,5),f*.28,0);if(hijos&&R()<.008)grieta(x,y,a+R(.5,1.1)*(R()<.5?-1:1),L*R(.2,.5),g*.55,f*.8,hijos-1)}};
for(let i=0;i<11;i++)grieta(R(0,W),R(0,W),R(0,6.28),R(500,1300),R(1.3,2.8),R(.6,1),2);for(let i=0;i<46;i++)grieta(R(0,W),R(0,W),R(0,6.28),R(60,260),.7,R(.2,.5),0);
for(let i=0;i<700;i++){const x=R(0,W),y=R(0,W);if(fr(x,y,5)<.5)continue;pinta(x,y,R(.7,2.6),R(.12,.4),0)}
const o=Buffer.alloc(W*W*3),r=Buffer.alloc(W*W*3);const gm=v=>Math.round(255*Math.min(1,Math.max(0,v<=.0031308?12.92*v:1.055*Math.pow(v,1/2.4)-.055)));
const alt=(x,y)=>{const i=m(y)*W+m(x);return -H[i]*1.1+fr(m(x),m(y),24)*.5};
for(let y=0;y<W;y++)for(let x=0;x<W;x++){const i=y*W+x;const hondo=fr(x,y,4),esc=Math.max(0,Math.min(1,(fr(x+300,y+90,7)-.54)*5)),fino=fr(x,y,60);const b=[.035+.07*hondo,.085+.12*hondo,.125+.155*hondo];const w=Math.min(1,G[i]*.85+esc*.55*(.6+.6*fino));const n=[.74,.82,.90];for(let c=0;c<3;c++)o[i*3+c]=gm((b[c]*(1-w)+n[c]*w)*(.9+.2*fino));
 r[i*3]=Math.max(0,Math.min(255,128-(alt(x+1,y)-alt(x-1,y))*60));r[i*3+1]=Math.max(0,Math.min(255,128+(alt(x,y+1)-alt(x,y-1))*60));r[i*3+2]=Math.round(255*Math.max(.12,.95-.75*w))}
const sal=(b,f)=>execFileSync('ffmpeg',['-v','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s',W+'x'+W,'-i','-','-q:v','2',f],{input:b});sal(o,process.argv[2]);sal(r,process.argv[3]);
