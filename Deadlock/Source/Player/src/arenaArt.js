import * as THREE from 'three';
import {buildCity, Batch} from './city.js';

const TAU=Math.PI*2, chalk=0xfff3d7, amber=0xffb12b, ink=0x17232b, neon=0x60effa;
const V=(r,u,t,h)=>[
    r.x+Math.cos(r.a)*u+Math.sin(r.a)*(t-.5)*r.d,
    h,
    r.z+Math.sin(r.a)*u-Math.cos(r.a)*(t-.5)*r.d
];
function quad(batch,a,b,c,d,color,light=1,falloff=1){
    batch.face([...a,...b,...c,...d],color,light,falloff);
}
function road(deck,r){
    // The strip mesh and tyres use the same parabolic surface.
    const half=r.w/2;
    const point=(x,t,y=.026)=>V(r,x,t,r.h*t*t+y);
    function band(x0,x1,t0,t1,y,c,l) {
        quad(deck,point(x0,t0,y),point(x1,t0,y),point(x1,t1,y),point(x0,t1,y),c,l);
    }
    const steps=20;
    for(let i=0;i<steps;i++){
        const a=i/steps,b=(i+1)/steps;
        band(-half,half,a,b,.019,i%5?0x38454f:0x3a4953,.85+.23*b);
        for(let side of [-1,1]){
            const e=side*half;
            quad(deck,V(r,e,a,0),V(r,e,b,0),point(e,b),point(e,a),0x293947,.77,.4);
            band(e,e-side*.46,a,b,.042,i%4<2?amber:ink);
            band(e-side*.55,e-side*.65,a,b,.034,chalk);
            band(e-side*.95,e-side*1.59,a,b,.03,0x273139,.83);
            if(i%4===0)band(e-side*.95,e-side*1.57,a,b,.035,0x54616b);
        }
        if(i%4===0)band(-half,half,a,a+.004,.036,ink);
    }
    band(-half,half,.988,1,.045,chalk,1.35);
    band(-half,half,.966,.983,.052,amber);
    // Three double chevrons on the launch surface, segmented to hug the curve.
    for(let j=0;j<3;j++)for(const side of [-1,1]){
        const base=.22+j*.245;
        for(let k=0;k<6;k++){
            const x=side*(k/6)*half*.59,z=side*((k+1)/6)*half*.59;
            const a=base+.104*(1-k/6),b=base+.104*(1-(k+1)/6);
            quad(deck,point(x,a,.068),point(z,b,.068),point(z,b+.072,.068),point(x,a+.072,.068),j===2?chalk:0xff7421,1.37);
        }
    }
    // The closed back has a contrasting X and reflectors when approached in reverse.
    const rear=(x,y)=>V(r,x,1.002,y*r.h);
    quad(deck,rear(-half,0),rear(half,0),rear(half,1),rear(-half,1),ink,1,.57);
    for(let side of [-1,1]){
        for(let j=1;j<6;j++){
            const u=half*side*j/6;
            const c=(x,y)=>V(r,x,1.004,y*r.h);
            quad(deck,c(u,.04),c(u+.1,.04),c(u+.1,.91),c(u,.91),0x404952);
        }
        const c=(x,y)=>V(r,x*half*side,1.007,y*r.h);
        quad(deck,c(-.22,.26),c(-.12,.26),c(.22,.74),c(.12,.74),0xff423b);
        quad(deck,c(.42,.82),c(.92,.82),c(.92,.87),c(.42,.87),0xff423b);
    }
}
function arc(b,x,z,r,wide,y,c,start=0,end=TAU,steps=48){
    const pt=(a,rad)=>[x+rad*Math.cos(a),y,z+rad*Math.sin(a)];
    for(let i=0;i<steps;i++){
        const a=start+(end-start)*i/steps,d=a+(end-start)/steps;
        quad(b,pt(a,r),pt(d,r),pt(d,r-wide),pt(a,r-wide),c);
    }
}
function nitro(b,p){
    const {x,z,r}=p;
    arc(b,x,z,r,r,.023,ink);
    arc(b,x,z,r,.16,.033,neon);
    arc(b,x,z,r-.46,.17,.034,0x187e9d);
    for(let j=0;j<8;j++){
        const a=TAU*j/8;
        arc(b,x,z,r+.24,.11,.028,neon,a,a+.52,5);
        arc(b,x,z,r*.88,.35,.04,0x168dcc,a+.19,a+.32,2);
    }
    const v=(u,t)=>[x+u,.052,z+t];
    quad(b,v(.83,-1.37),v(-1,.21),v(-.07,.21),v(.14,-.21),neon,1.45);
    quad(b,v(-.83,1.37),v(1,-.21),v(.07,-.21),v(-.14,.21),neon,1.45);
}
function boundary(b,a){
    const {edge:e,bank:r,wallHeight:height}=a;
    const n=Math.round(e/8),len=2*e/n;
    const top=e-r,rail=a.layout==='park'?neon:amber;
    for(let side=0;side<4;side++){
        const si=[0,1,0,-1][side],co=[1,0,-1,0][side];
        const p=(u,v,y)=>[co*u+si*v,y,si*u-co*v];
        const lift=t=>r*(1-Math.cos(t));
        const distance=t=>top+r*Math.sin(t);
        const roll=(k,t)=>p(k*distance(t),distance(t),lift(t));
        for(let j=0;j<16;j++){
            const t=j*Math.PI/32,g=t+Math.PI/32;
            const tone=j<2?ink:j===2?rail:j===14?ink:0x50616c;
            quad(b,roll(-1,t),roll(1,t),roll(1,g),roll(-1,g),tone,1.1-j*.029,.89);
        }
        function panel(u,w,y,h,color,depth=e-.02,light=1){
            quad(b,p(u-w/2,depth,y),p(u+w/2,depth,y),p(u+w/2,depth,y+h),p(u-w/2,depth,y+h),color,light);
        }
        panel(0,2*e,r,3.16,ink,e);
        panel(0,2*e,r+3.16,.29,rail,e);
        panel(0,2*e,height-.28,.28,rail,e);
        for(let j=0;j<n;j++){
            const u=(j+.5)*len-e;
            panel(u-len/2,.32,r,height-r,0x273540,e-.028);
            panel(u-len/2,.08,r+3.4,height-r-3.7,rail,e-.051);
            panel(u,len-.7,r+.24,2.68,0x2a3e48);
            for(let k=0;k<6;k++){
                const l=u+len*(k-2.5)/6.9;
                const arrow=(x,y)=>p(l+x,e-.042,r+y);
                quad(b,arrow(-.89,.58),arrow(-.22,.58),arrow(.86,1.56),arrow(.16,1.56),rail);
                quad(b,arrow(.16,1.56),arrow(.86,1.56),arrow(-.22,2.54),arrow(-.89,2.54),rail);
            }
            for(let k=0;k<4;k++){
                const l=u+(k-1.5)*len*.25;
                for(let j=2;j<15;j++){
                    const at=(u,t)=>p(l+u,distance(t)-.028,lift(t)+.027);
                    const t=j*TAU/64,g=t+TAU/64;
                    const half=k===0?.09:.025;
                    quad(b,at(-half,t),at(half,t),at(half,g),at(-half,g),ink);
                }
            }
        }
        for(let y=r+5;y<height;y+=3)panel(0,2*e,y,.055,0x405360,e);
        const count=Math.round(e/6);
        for(let j=0;j<count;j++){
            const u=top*(2*(j+.5)/count-1);
            const at=(x,y)=>p(u+x,top+y,.044);
            quad(b,at(-4,-.55),at(4,-.55),at(4,-.29),at(-4,-.29),rail);
        }
    }
}

// Render the upper net only near the camera when a car climbs past the
// wall-ride limit. The rest of the sky stays clear for tracking opponents.
function safetyNet(scene,{edge,ceiling,wallHeight}){
    const b=new Batch(),cells=Math.round(edge/6),step=2*edge/cells;
    const roof=(x,z,w,d,c=0xa4d8de)=>b.top(x,ceiling,z,w,d,c);
    for(let j=0;j<=cells;j++){
        const u=j*step-edge,t=j%2?.052:.09;
        roof(u,0,t,edge*2);roof(0,u,edge*2,t);
        for(let k=0;k<=cells;k++){
            const v=k*step-edge;
            roof(u,v,1.85,.16,neon);
            roof(u,v,.16,1.85,neon);
        }
        for(let side=0;side<4;side++){
            const x=[u,-edge,u,edge][side],z=[edge,u,-edge,u][side];
            b.wall(x,(ceiling+wallHeight)/2,z,t,ceiling-wallHeight,0xa4d8de,side);
            b.wall(x,ceiling-.15,z,step,.3,neon,side);
            if(j<cells)for(let k=1;k<4;k++){
                b.wall(x+(side%2?0:step/2),wallHeight+k*(ceiling-wallHeight)/4,
                    z+(side%2?step/2:0),step,.074,0xa4d8de,side);
            }
        }
    }
    const net=b.bake(scene,'Upper catch net');
    net.material.dispose();
    net.material=new THREE.ShaderMaterial({
        vertexColors:true,side:THREE.DoubleSide,transparent:true,depthWrite:false,forceSinglePass:true,
        vertexShader:`
            varying vec3 tint, pos;
            void main(){
                tint=color;
                pos=position;
                gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);
            }
        `,
        fragmentShader:`
            varying vec3 tint, pos;
            void main(){
                float fade=smoothstep(11.,29.,cameraPosition.y)
                    *(1.-smoothstep(12.,54.,distance(pos,cameraPosition)));
                gl_FragColor=vec4(tint,.65*fade);
                #include <colorspace_fragment>
            }
        `
    });
}

export function addArena(scene,arena){
    buildCity(scene,arena.blocks,arena);
    const b=new Batch();
    boundary(b,arena);
    for(const r of arena.ramps)road(b,r);
    for(const pad of arena.pads)nitro(b,pad);
    if(arena.layout==='park'){
        for(const r of [6.1,6.5,arena.pitch*1.45,arena.pitch*1.52])
            arc(b,0,0,r,.17,.016,r<10?chalk:0xb6c2c5,0,TAU,160);
    }
    const surfaces=b.bake(scene,'Launch decks, wall ride and boost lanes');
    surfaces.material.side=THREE.DoubleSide;
    safetyNet(scene,arena);
}
