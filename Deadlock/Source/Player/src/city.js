import * as THREE from 'three';

// Static scenery is baked in a few batches. All gameplay collision data comes
// from the same blocks as these buildings. The details never extend into a lane.
const AX = [1, 0, -1, 0], AZ = [0, 1, 0, -1];
const SUN = new THREE.Vector3(.46, .55, -.8);
const GLOW = 0xffe2a4, GOLD = 0xfbae31, INK = 0x233242, ZINC = 0x79909a;
const colors = new Map();
function tint(c) {
  if (!colors.has(c)) colors.set(c, new THREE.Color(c));
  return colors.get(c);
}
function seeded(seed) {
  return () => (seed = Math.imul(seed, 1664525) + 1013904223 >>> 0) / 4294967296;
}
function canvas(w,h) {
  const c = document.createElement('canvas');
  c.width = w; c.height = h;
  return c.getContext('2d', {alpha:false});
}
function texture(ctx, repeat=false) {
  const t = new THREE.CanvasTexture(ctx.canvas);
  t.colorSpace = THREE.SRGBColorSpace;
  t.anisotropy = 4;
  if (repeat) t.wrapS = t.wrapT = THREE.RepeatWrapping;
  return t;
}

export class Batch {
  constructor() {
    this.pos = []; this.rgb = []; this.uv = []; this.idx = [];
  }
  face(p, hex, light=1, floor=1, uv=null) {
    const c = tint(hex), i = this.pos.length/3;
    this.pos.push(...p);
    for(let j=0;j<4;j++){
      const b=light*(j<2?floor:1);
      this.rgb.push(c.r*b,c.g*b,c.b*b);
    }
    if(uv) this.uv.push(...uv);
    this.idx.push(i,i+1,i+2,i+2,i+3,i);
  }
  top(x,y,z,w,d,c,k=1){
    const l=x-w*.5,r=x+w*.5,b=z+d*.5,f=z-d*.5;
    this.face([l,y,b,r,y,b,r,y,f,l,y,f],c,k);
  }
  wall(x,y,z,w,h,c,side,k=1,b=1,uv=null){
    const i=AX[side]*w*.5, j=AZ[side]*w*.5, bot=y-h*.5, top=y+h*.5;
    this.face([x-i,bot,z-j,x+i,bot,z+j,x+i,top,z+j,x-i,top,z-j],c,k,b,uv);
  }
  box(x,y,z,w,h,d,c,k=1,b=1,base=false) {
    const sx=w*.5, sz=d*.5;
    this.top(x,y+.5*h,z,w,d,c,k*1.12);
    this.wall(x,y,z+sz,w,h,c,0,k*.6,b);
    this.wall(x-sx,y,z,d,h,c,1,k*.52,b);
    this.wall(x,y,z-sz,w,h,c,2,k*1.08,b);
    this.wall(x+sx,y,z,d,h,c,3,k*.84,b);
    if(base) this.top(x,y-.5*h,z,-w,d,c,k*.42);
  }
  // Horizontal or diagonal cylindrical struts, with flat facets.
  rod(ax,ay,az,bx,by,bz,r,c,n=6) {
    const a=new THREE.Vector3(ax,ay,az), b=new THREE.Vector3(bx,by,bz);
    const v=b.clone().sub(a).normalize();
    const p=new THREE.Vector3(Math.abs(v.x)<.85?1:0,Math.abs(v.x)<.85?0:1,0);
    p.cross(v).normalize();
    const q=v.clone().cross(p);
    const at=i=>p.clone().multiplyScalar(Math.cos(i*2*Math.PI/n)).addScaledVector(q,Math.sin(i*2*Math.PI/n));
    for(let i=0;i<n;i++) {
      const s=at(i), t=at(i+1), l=.55+.55*Math.max(0,s.dot(SUN));
      const vert=(center,dir)=>center.clone().addScaledVector(dir,r).toArray();
      this.face([...vert(a,s),...vert(a,t),...vert(b,t),...vert(b,s)],c,l);
    }
  }
  bake(scene,name,map=null,groundShadow=null) {
    const geo=new THREE.BufferGeometry();
    geo.setAttribute('position',new THREE.Float32BufferAttribute(this.pos,3));
    geo.setAttribute('color',new THREE.Float32BufferAttribute(this.rgb,3));
    geo.setIndex(this.idx);
    const params={vertexColors:true,map,toneMapped:false};
    if (groundShadow) {
      const shadowUV=[];
      for(let i=0;i<this.pos.length;i+=3){
        const x=this.pos[i],z=this.pos[i+2];
        this.uv.push(x/15,z/15);
        shadowUV.push(.5+x/304,.5-z/304);
      }
      geo.setAttribute('uv1',new THREE.Float32BufferAttribute(shadowUV,2));
      params.aoMap=groundShadow;
    }
    if (this.uv.length) geo.setAttribute('uv',new THREE.Float32BufferAttribute(this.uv,2));
    const mesh=new THREE.Mesh(geo,new THREE.MeshBasicMaterial(params));
    mesh.name=name;
    scene.add(mesh);
    return mesh;
  }
}

// Text, enamel signs, window grids and industrial shutters share one atlas.
function makeAtlas(){
  const ctx=canvas(2048,2048), rnd=seeded(2129), tags={};
  function panel(name,x,y,w,h,fn) {
    ctx.save();ctx.translate(x,y);ctx.beginPath();ctx.rect(0,0,w,h);ctx.clip();
    fn(w,h);ctx.restore();
    const l=(x+1)/2048,r=(x+w-1)/2048,t=1-(y+1)/2048,b=1-(y+h-1)/2048;
    tags[name]=[l,b,r,b,r,t,l,t];
  }
  function rect(x,y,w,h,c){
    ctx.fillStyle=c;ctx.fillRect(x,y,w,h);
  }
  function label(text,x,y,w,h,c,align='left'){
    ctx.fillStyle=c;ctx.font='900 '+h+'px Arial, sans-serif';ctx.textAlign=align;
    ctx.fillText(text,x,y,w);
  }
  function fade(x,y,w,h,hi,lo) {
    let grad=ctx.createLinearGradient(x,y,x,y+h);
    grad.addColorStop(0,hi);grad.addColorStop(1,lo);
    rect(x,y,w,h,grad);
  }
  function stripe(x,y,w,h,fg,bg,step=72){
    ctx.save();ctx.beginPath();ctx.rect(x,y,w,h);ctx.clip();
    rect(x,y,w,h,bg);ctx.fillStyle=fg;
    for(let u=-step;u<w+step;u+=step){
      ctx.beginPath();
      ctx.moveTo(x+u,y);ctx.lineTo(x+u+step*.5,y);
      ctx.lineTo(x+u+step*.5-h*.48,y+h);ctx.lineTo(x+u-h*.48,y+h);
      ctx.fill();
    }
    ctx.restore();
  }
  const palettes=[
    ['#72888b','#324f5d','#263741','#dbc6a9'],
    ['#c6b69f','#445965','#554945','#f0b440'],
    ['#9b6652','#3b464e','#503f3a','#ce4f30'],
    ['#657984','#244254','#1f303b','#3ebcbd']
  ];
  for(let s=0;s<4;s++) {
    const [wall,glass,frame,accent]=palettes[s];
    for(let variant=0;variant<2;variant++) panel('window'+s+variant,s*512,variant*256,512,256,()=>{
      rect(0,0,512,256,wall);
      if(s===2) for(let row=-1;row<17;row++) for(let j=-1;j<11;j++) {
        rect(j*52+(row%2)*26,row*16,50,14,'rgba(245,174,139,'+rnd()*.23+')');
      }
      if(s===1) {
        rect(254,0,3,256,'#928479');
        rect(0,225,512,4,'#a89785');
      }
      const panes=[4,3,4,5][s], edge=[7,38,34,3][s], gap=[3,11,4,2][s], y=[35,46,52,9][s], h=[149,129,118,218][s];
      const dx=(512-edge*2)/panes;
      rect(edge-5,y-4,522-edge*2,h+12,frame);
      for(let j=0;j<panes;j++) {
        const x=edge+j*dx+gap*.5, w=dx-gap;
        const lit=rnd()<(variant?.43:.04);
        fade(x,y,w,h,lit?'#e49b53':glass,lit?'#ffde8c':(rnd()>.45?'#708b95':'#445e6f'));
        rect(x+1,y,2,h,'#a3b4b445');
        rect(x,y,w,13,'#10162366');rect(x,y+14,w,6,'#c28b642b');
        if(s!==3) rect(x,y+h*.35,w,5,frame);
        if(s===2) {
          rect(x,y+h*.68,w,4,frame);rect(x+dx*.46,y,4,h,frame);
        }
        if(rnd()<.25) rect(x,y,w,28+rnd()*55,'#10162342');
      }
      rect(edge-7,y+h+6,526-2*edge,5,'#ebe6da60');
      fade(0,y+h+10,512,22,'#131e2847','#11192600');
      fade(0,0,512,27,'#121d2540','#121d2500');
    });
    panel('garage'+s,s*512,512,512,288,()=>{
      rect(0,0,512,288,'#27323b');
      for(let y=18;y<285;y+=14){
        rect(16,y,480,12,s%2?'#52616a':'#8a8c86');
        rect(16,y,480,2,'#c8d8d34d');
      }
      for(let x=35;x<490;x+=76) {
        rect(x-2,72,63,29,'#b2c2b8');rect(x,74,59,24,'#233343');
      }
      rect(0,0,512,12,accent);rect(0,19,512,7,'#151d28');
      rect(0,15,9,273,frame);rect(503,15,9,273,frame);
      fade(0,216,512,72,'#151b2900','#121821c4');
    });
  }
  const emblems=[
    ['FOUNDRY','#fbc047','#172a35','HEAVY INDUSTRIES'],
    ['KILO  07','#18313c','#f3ebd2','FREIGHT TERMINAL'],
    ['REDLINE','#c53928','#fff0ca','MOTOR WORKS'],
    ['PORT  9','#225969','#f7e3c0','SHIPPING & STORAGE'],
    ['IRON CO.','#323c47','#f8c050','DISTRICT  04'],
    ['PITSTOP','#c0452d','#ffe1b1','TIRES   /   OIL   /   GAS'],
    ['STACK','#225463','#d1ebe4','METAL RECYCLING'],
    ['DEPOT','#e29a33','#192734','TRANSIT  /  SOUTH']
  ];
  emblems.forEach(([name,bg,fg,subtitle],i)=>panel('sign'+i,i%4*512,800+Math.floor(i/4)*176,512,176,()=>{
    rect(0,0,512,176,'#1f2b32');rect(5,5,502,166,bg);
    rect(13,12,6,152,fg);rect(493,12,6,152,fg);
    label(name,256,110,456,113,fg,'center');
    label(subtitle,256,149,397,27,fg,'center');
    for(let k=0;k<90;k++)rect(rnd()*512,rnd()*176,rnd()*20,2,'#16191f1e');
  }));
  for(let j=0;j<8;j++) panel('number'+j,j*256,1152,256,384,()=>{
    const c=['#e74d26','#267785','#ffb132','#385064'][j%4],fg=j%4===2?'#152331':'#eceadd';
    rect(0,0,256,384,c);
    stripe(0,0,256,32,fg,c,55);
    label('SECTOR',128,105,215,54,fg,'center');
    label('0'+(j+1),128,277,204,208,fg,'center');
    rect(22,306,212,8,fg);rect(22,326,150,8,fg);
  });
  panel('hazard',0,1536,1024,126,()=>stripe(0,0,1024,126,'#252c35','#ffc042',128));
  panel('chev',1024,1536,1024,126,()=>{
    rect(0,0,1024,126,'#172633');
    for (let i=0;i<8;i++){
      ctx.beginPath();ctx.moveTo(i*128+31,6);ctx.lineTo(i*128+96,63);ctx.lineTo(i*128+31,120);
      ctx.lineWidth=31;ctx.strokeStyle='#ffb935';ctx.stroke();
    }
  });
  panel('fence',0,1664,1024,384,()=>{
    rect(0,0,1024,384,'#455361');
    for(let j=0;j<1024;j+=26){
      rect(j,0,7,384,'#333f4c');rect(j+7,0,3,384,'#57626a');
    }
    rect(0,0,1024,16,'#252d38');rect(0,360,1024,24,'#252d38');
    rect(438,66,148,155,'#f0a13d');label('!',512,189,105,146,'#283443','center');
  });
  panel('power',1024,1664,1024,384,()=>{
    rect(0,0,1024,384,'#2a3744');
    for(let j=0;j<1024;j+=64){
      rect(j,0,6,384,'#1a2a38');
      for(let y=19;y<350;y+=17) rect(j+6,y,57,4,'#8999a7');
    }
    label('DANGER',512,237,760,144,'#efb353','center');
  });
  return {tags,map:texture(ctx)};
}

// The sky uses world directions so camera motion never reveals a seam.
function sky(scene){
  scene.background=new THREE.Color(0xf3c4a2);
  scene.fog=new THREE.FogExp2(0xe7bea2,.0062);
  const dome=new THREE.Mesh(new THREE.SphereGeometry(1,32,18),new THREE.ShaderMaterial({
    depthWrite:false,side:THREE.BackSide,toneMapped:false,
    vertexShader:`
      varying vec3 v;
      void main(){
        v = position;
        vec4 p = projectionMatrix * vec4(mat3(viewMatrix)*position,1.);
        gl_Position = p.xyww;
      }`,
    fragmentShader:`
      varying vec3 v;
      void main(){
        vec3 d=normalize(v);
        vec3 s=normalize(vec3(.46,.205,-.8));
        float h=max(d.y,0.);
        float a=length(d-s);
        vec3 col=mix(vec3(1.,.66,.41),vec3(.20,.43,.61),smoothstep(.02,.56,h));
        col=mix(col,vec3(.037,.135,.28),smoothstep(.33,1.,h));
        float wave=sin(d.x*6.+d.z*8.+h*18.)*.27;
        float wisps=sin(h*83.+wave*5.+d.z*2.)+.65*sin(h*150.+d.x*12.+d.z*7.)+.4*cos(h*370.+d.z*21.);
        col+=vec3(.17,.115,.08)*smoothstep(.65,1.6,wisps)*smoothstep(.05,.27,h)*(1.-smoothstep(.35,.63,h));
        col+=vec3(.72,.31,.09)*exp(-a*4.2)+vec3(1.,.6,.2)*exp(-a*15.);
        col=mix(col,vec3(1.,.99,.84),1.-smoothstep(.035,.036,a));
        gl_FragColor=vec4(col,1.);
        #include <colorspace_fragment>
      }`
  }));
  dome.frustumCulled=false;dome.renderOrder=-50;dome.name='Copper sky';scene.add(dome);
  scene.add(new THREE.HemisphereLight(0xfff6ed,0x968bac,1.9));
  const key=new THREE.DirectionalLight(0xffdbb5,2.25);
  key.position.copy(SUN).multiplyScalar(100);scene.add(key);
  const rim=new THREE.DirectionalLight(0xb2d7ff,1.05);
  rim.position.set(-40,20,65);scene.add(rim);
}

// Project each collider into a single ground lightmap. This avoids a shadow
// camera for every frame on phones while retaining long directional shadows.
function shade(blocks,ramps=[]) {
  const size=1536,ctx=canvas(size,size);
  ctx.fillStyle='#fff';ctx.fillRect(0,0,size,size);
  ctx.translate(size/2,size/2);ctx.scale(size/304,size/304);
  for(const b of blocks) {
    const x=b.x-b.w*.5,z=b.z-b.d*.5,u=x+b.w,v=z+b.d;
    const dx=-SUN.x*b.h/SUN.y, dz=-SUN.z*b.h/SUN.y;
    ctx.fillStyle='#797979';ctx.beginPath();
    for(let p of [[x,z],[u,z],[u,v],[u+dx,v+dz],[x+dx,v+dz],[x+dx,z+dz]])ctx.lineTo(...p);
    ctx.closePath();ctx.fill();
  }
  // A ramp's lip and footprint cast a single tapered shadow.
  for(const r of ramps){
    const x=Math.cos(r.a)*r.w*.5,z=Math.sin(r.a)*r.w*.5;
    const dx=-SUN.x*r.h/SUN.y,dz=-SUN.z*r.h/SUN.y;
    const px=r.x+Math.sin(r.a)*r.d*.5,pz=r.z-Math.cos(r.a)*r.d*.5;
    ctx.fillStyle='#797979';ctx.beginPath();
    for(const [u,v] of [[x,z],[-x,-z],[-x+dx,-z+dz],[x+dx,z+dz]])ctx.lineTo(px+u,pz+v);
    ctx.closePath();ctx.fill();
  }
  ctx.fillStyle='#00000023';
  for(const b of blocks) {
    for(let e of [2.7,2.15,1.55,.8,.4]) {
      ctx.fillRect(b.x-b.w*.5-e,b.z-b.d*.5-e,b.w+2*e,b.d+2*e);
    }
  }
  const t=texture(ctx);t.colorSpace=THREE.NoColorSpace;t.channel=1;
  return t;
}
function asphalt(dust=false){
  const n=512,ctx=canvas(n,n),rnd=seeded(901),px=ctx.createImageData(n,n);
  for(let i=0;i<n*n*4;i+=4) {
    const level=218+Math.floor((rnd()-.5)*47+(rnd()-.5)*22);
    px.data[i]=px.data[i+1]=px.data[i+2]=level;px.data[i+3]=255;
  }
  ctx.putImageData(px,0,0);
  for(let k=0;k<150;k++){
    let x=rnd()*n,y=rnd()*n;
    const w=6+rnd()*86;
    ctx.fillStyle=rnd()<.55?'#23232309':'#eeeeee1a';
    ctx.fillRect(x,y,w,w*.54);
  }
  for(let k=0;k<5;k++){
    let x=rnd()*n,y=rnd()*n;
    ctx.beginPath();ctx.moveTo(x,y);
    for(let i=0;i<26;i++){x+=rnd()*11-4;y+=rnd()*8-2;ctx.lineTo(x,y)}
    ctx.strokeStyle='#17171730';ctx.lineWidth=1.25;ctx.stroke();
  }
  if(dust){
    for(let j=0;j<1350;j++){
      const u=rnd()*n,v=rnd()*n,s=.3+Math.pow(rnd(),3)*3;
      ctx.fillStyle=j%3?'#6e482735':'#fffffe55';
      ctx.fillRect(u,v,1.63*s,s);
    }
  }
  return texture(ctx,true);
}

function streets(scene,blocks,arena){
  const ground=new Batch(), markings=new Batch(),rnd=seeded(57245);
  const dust=arena?.layout==='salvage';
  const road=asphalt(dust),shadow=shade(blocks,arena?.ramps);
  const park=arena?.layout==='park'||dust,edge=arena?.edge??150;
  const scale=(arena?.pitch??28)/28;
  if(arena)ground.top(0,-.18,0,2*edge+320,2*edge+320,dust?0x836747:0x535664);
  ground.top(0,0,0,2*edge+4,2*edge+4,dust?0xb39070:park?0x414e5c:0x606773);
  if(!dust)ground.top(0,.002,0,46*scale,46*scale,park?0x536571:0x778087);
  ground.bake(scene,'Bitumen',road,shadow);
  const white=0xdedbcc, yellow=0xffb936;
  const n=arena && edge<150?3:5;
  for(let s=0;s<2;s++)for(let i=-n;i<=n;i+=2)for(let j=-(n-1)/2;j<=(n-1)/2;j++){
    const x=i*28,z=j*56;
    function line(u,v,w,d,c,light=1){
      if(!s)markings.top(x+u,.006,z+v,w,d,c,light);
      else markings.top(z+v,.006,x+u,d,w,c,light);
    }
    // Twin center line, interrupted at the four-way crossings.
    for(let side of [-1,1]){
      if(park){
        if(!dust)for(let offset=-6;offset<=6;offset+=4)line(side*6.4,offset,.22,1.9,white,.56);
        continue;
      }
      line(side*.21,0,.14,29,yellow);
      line(side*7.48,0,.16,33,white,.9);
      for(let p=-12;p<=12;p+=6)line(4.05*side,p,.14,3.2,white,.9);
      line(side*3.88,side*13.75,6.85,.36,white);
      for(let k=-7;k<=7;k++){
        line(.97*k,side*16.25,.52,2.68,white,.67+.32*rnd());
      }
      if(Math.abs(i)===n) {
        for(let j=-4;j<=4;j++)line(side*8.66,j*3.6,1.92,.2,yellow);
      }
      // Darker tire paths.
      for(let k=0;k<2;k++){
        line(side*(1.05+k*1.78),0,.45,26.7,0x535a66);
      }
    }
  }
  for(let i=-n;i<=n;i+=2)for(let j=-n;j<=n;j+=2) {
    if(rnd()<.53 && i!==-1)continue;
    const angle=rnd()*6.28, x=i*28+rnd()*3-1.5,z=j*28+rnd()*3-1.5;
    const sweep=.5+rnd()*5,rad=4+rnd()*2;
    for(let k=0;k<38;k++){
      const a=angle+sweep*k/38,b=angle+sweep*(k+1)/38;
      for(const d of [rad-1,rad+1]){
        const p=(t,r)=>[x+Math.sin(t)*r,.005,z+Math.cos(t)*r];
        const fade=Math.max(0,1-Math.min(k,37-k)*.11);
        markings.face([...p(a,d+.17),...p(b,d+.17),...p(b,d-.17),...p(a,d-.17)],dust?0x8c6c50:0x434b58,.92+fade*.93+rnd()*.18);
      }
    }
  }
  if(dust){
    // Paired tracks fade in and out around the truck lanes.
    for(let side of [-1,1])for(const x of [-28,28,-63.84,63.84]){
      for(let j=-53;j<54;j++){
        const u=x+side*1.48+Math.sin(j*.085)*.72;
        const z=j*1.46;
        markings.top(u,.006,z,.37,1.48,0xa4805f,.9+.14*rnd());
        if(j%2===0)markings.top(u,.009,z,.5,.27,0x997658);
      }
    }
  }
  for(let sign of [-1,1]){
    for(let j=0;j<5;j++){
      if(!park)markings.top(sign*(4+j*4),.005,0,.16,11,white);
    }
  }
  for(let i=0;i<markings.pos.length;i+=3){
    markings.pos[i]*=scale;
    markings.pos[i+2]*=scale;
  }
  markings.bake(scene,'Lane markings',road,shadow);
}

// Each facade uses a local coordinate system: u goes along the wall, v out
// toward the road. Depth is kept to the thickness of the curb.
function structure(b,id,m,t,tags,rnd,drivable=false) {
  const {x,z,w,d,h,style:s}=b;
  const metal=[0x536975,0x958574,0x714c40,0x365060][s], trim=[0xf2ab33,0xf5d8a5,0xf26639,0x63c0c1][s];
  const light=[.71,.64,1.07,1],base=[0x4c5865,0x786e67,0x675753,0x425967][s];
  const section=(Math.floor((b.x+150)/100)+3*Math.floor((b.z+150)/100)+16)%8;
  const roof=drivable?h-.48:h;
  const slab=Math.min(4.5,roof*.53), floorCount=Math.max(1,Math.round((roof-slab)/3.9));
  const floorHeight=(roof-slab)/floorCount;
  m.box(x,.081,z,w+3,.162,d+3,0x91928f,.89);
  m.box(x,.176,z,w+2.7,.055,d+2.7,0x8a8b8b,.9);
  m.box(x,slab*.5,z,w,slab,d,base,.94,.55);
  m.box(x,slab,z,w+.99,.35,d+.99,0x293a43);
  m.box(x,slab+.23,z,w+1.03,.12,d+1.03,trim);
  m.box(x,roof+.15,z,w+.56,.5,d+.56,metal);
  m.box(x,roof+.42,z,w+.68,.11,d+.68,ZINC);
  m.top(x,roof+.49,z,w-.5,d-.5,0x495963);
  for(let side=0;side<4;side++){
    if(b.outside && (b.facing+2)%4===side)continue;
    const width=side%2?d:w, length=side%2?w:d;
    const X=(u,v)=>x+u*AX[side]-(length/2+v)*AZ[side];
    const Z=(u,v)=>z+u*AZ[side]+(length/2+v)*AX[side];
    const wall=(u,y,v,a,b,tag,k=1,r=1)=>t.wall(X(u,v),y,Z(u,v),a,b,0xffffff,side,light[side]*k,r,tags[tag]);
    function piece(u,y,v,a,b,c,col,k=1,shade=1,under=false){
      m.box(X(u,v),y,Z(u,v),side%2?c:a,b,side%2?a:c,col,k,shade,under);
    }
    function face(u,y,v,a,b,col,k=1){
      m.wall(X(u,v),y,Z(u,v),a,b,col,side,light[side]*k);
    }
    const bays=Math.max(1,Math.round(width/8));
    const bay=width/bays;
    // Office floors and the repeated factory sash windows.
    for(let f=0;f<floorCount;f++){
      const y=slab+(f+.5)*floorHeight;
      for(let k=0;k<bays;k++){
        const u=-width*.5+(k+.5)*bay;
        wall(u,y,0,bay+.004,floorHeight+.004,'window'+s+(rnd()>.74?1:0),.93,.85);
      }
      if(s!==1 || f%2===0)piece(0,y+floorHeight*.5-.08,.085,width,.14,.24,metal,1,.67);
    }
    // The lower storeys outside the fence are obscured by the bank.
    if(b.outside)continue;
    for(let i=0;i<bays;i++){
      let u=(i-bays*.5)*bay;
      piece(u+.17,(h+slab)/2,.08,.32,h-slab,.26,metal,1,.57);
      piece(u+.16,slab*.5,.11,.52,slab,.3,metal,.88,.62);
      u+=bay*.5;
      const first=i===0&&width>14;
      const dock=(id+side+i)%4;
      if(first){
        wall(u-1.45,slab*.5+.19,.05,2.26,slab*.74,'number'+section);
        piece(u+1.36,1.68,.065,1.86,2.95,.14,INK,.83);
        face(u+1.36,1.68,.144,1.59,2.74,0x4a6574);
        face(u+1.36,2.21,.15,1.16,.67,0x182d3a);
        face(u+1.84,1.4,.15,.47,.07,ZINC);
        piece(u+1.36,3.21,.25,1.72,.13,.61,GLOW,1.5,1,true);
      } else if(dock===2){
        wall(u,slab*.5+.19,.03,bay*.84,slab*.72,'fence');
        face(u,slab*.88,.05,bay*.87,.078,GOLD);
      } else {
        wall(u,slab*.47,.052,bay*.82,slab*.85,'garage'+s,1,.74);
        piece(u,slab-.38,.31,bay*.85,.23,.74,INK,1,1,true);
        face(u,slab-.36,.701,bay*.68,.084,GLOW,1.3);
        for(let sign of [-1,1]) {
          piece(u+sign*bay*.42,.78,.5,.19,1.21,.19,GOLD);
          piece(u+sign*bay*.42,1.15,.5,.195,.15,.195,INK);
        }
      }
    }
    // Recessed joints and a painted curb every four metres.
    const cuts=Math.ceil(width/3.1);
    for(let i=0;i<cuts;i++){
      let u=width*(i/cuts-.5);
      m.top(X(u,.78),.205,Z(u,.78),side%2?1.15:.025,side%2?.025:1.15,0x696e75);
      if(!(i%2))face(u+width/cuts*.5,.11,1.505,width/cuts,.13,trim);
    }
    // Industrial shop fascia, window fins and conduit.
    if((!drivable||h>=9) && width>16 && ((id+side)%3!==2 || h<14)) {
      const u=width*.12, y=slab+2.2, a=Math.min(width*.58,11.4);
      piece(u,y,.28,a+.24,3.61,.58,INK,1,1,true);
      wall(u,y,.595,a,3.4,'sign'+(id===15&&side===0?0:(id*3+side)%8),1.12);
      for(const q of [-1,1])piece(u+q*a*.32,y+1.9,.5,.85,.13,.5,GLOW,1.5,1,true);
    }
    const far=width*.5-1;
    if(h>11) {
      piece(far,h*.5,.26,1.29,h,.56,metal,.85,.64);
      face(far,h*.5,.557,.5,h,trim,1.11);
      face(far,h*.5,.56,.19,h,0xe4ceaa,1.21);
    }
    // Warm spill from the under-awning wall lights.
    for(const dir of [-1,1]) {
      const u=dir*(width*.5-1.5);
      piece(u,3.97,.53,.83,.2,.48,INK,1,1,true);
      face(u,3.94,.782,.68,.11,GLOW,1.55);
    }
    if((!drivable||h>=8) && (id+side)%2===0 && width>15) {
      const u=-width*.5+1.12;
      piece(u,3.46,.8,.14,6.5,.14,0x26323c);
      piece(u,6.56,1.42,.15,.15,1.46,0x26323c,1,1,true);
      piece(u,6.49,2.18,.52,.19,1.3,0x2d3944,1,1,true);
      piece(u,6.37,2.18,.43,.07,1.19,GLOW,2.25,1,true);
      piece(u,3.4,.8,.15,.16,.15,GOLD);
      piece(u,.69,.8,.27,1,.27,0x53626e);
    }
  }
  if(drivable){
    // Every playable roof is a flat landing platform registered at height h.
    const n=Math.floor(Math.min(w,d)/3);
    for(let q of [-1,1]){
      m.top(x+q*(w/2-1.1),h+.034,z,.15,d-1.92,trim,1.19);
      m.top(x,h+.035,z+q*(d/2-1.1),w-1.92,.15,trim,1.19);
      for(const sign of [-1,1]){
        const a=x+q*(w/2-1.6),r=z+sign*(d/2-1.6);
        m.top(a,h+.039,r,.43,2.19,GLOW);
        m.top(a,h+.04,r,2.19,.43,GLOW);
      }
      for(let j=0;j<n;j++){
        m.top(x+q*(w/2-.5),h+.044,z+(j-(n-1)*.5)*2,.35,1.1,GOLD);
      }
    }
    const s=Math.min(w,d)*.32;
    m.top(x,h+.028,z,s+.44,s+.44,INK);
    m.top(x,h+.034,z,s,s,0x778c91);
    for(const q of [-1,1])m.top(x+q*.22*s,h+.046,z,.15*s,.64*s,GLOW);
    m.top(x,h+.048,z,.45*s,.14*s,GLOW);
    return;
  }
  // Utility sheds and rooftop silhouettes.
  const dx=x+w*.18,dz=z-d*.13;
  m.box(dx,h+1.57,dz,w*.38,2.2,d*.4,0x596772,1,.63);
  m.box(dx,h+2.77,dz,w*.38+.32,.19,d*.4+.36,0x354753);
  for(let q=-1;q<2;q++)m.box(dx+q*w*.102,h+3,dz,w*.075,.72,d*.27,0x8a8983);
  if(id%4===0) {
    for(let j=0;j<2;j++){
      const a=x-w*.21, r=z+d*(.15-j*.28), lift=6+j*3;
      m.rod(a,h,r,a,h+lift,r,.78,0x724139,10);
      for(let k=0;k<2;k++)m.rod(a,h+lift-.6-k*1.35,r,a,h+lift-k*1.35,r,.8,0xe1c4a7,10);
      m.rod(a,h+lift,r,a,h+lift+.3,r,.89,INK,10);
    }
  } else if(id%4===1){
    const a=x-w*.19;
    m.box(a,h+3.56,z,2.9,3.11,3.1,0x955a42);
    for(const sign of [-1,1])m.box(a+sign*1.25,h+1.25,z,.18,1.71,2.58,INK);
    m.box(a,h+5.2,z,3.15,.38,3.34,INK);
    m.box(a,h+3.02,z,3,.24,3.2,INK);
  } else if(rnd()>.15){
    m.box(dx,h+6.05,dz,.16,7,.16,INK);
    for(let i=0;i<3;i++)m.box(dx,h+6.6+i*.83,dz,2.29-i*.33,.1,.12,INK);
    m.box(dx,h+9.63,dz,.29,.28,.29,0xff4c18,1.45);
  }
}

function wreck(m,{x,z,w,d,h},y=0,paint=0xa44f2f) {
  const steel=0x4a4641;
  m.box(x,y+h*.33,z,w,h*.57,d,paint,1,.54,true);
  m.box(x-.06*w,y+h*.74,z,.56*w,.45*h,d*.83,steel,.87,.8,true);
  m.box(x-.06*w,y+h*.97,z,.57*w,.06*h,d*.85,paint);
  for(const q of [-1,1]){
    const sx=x+q*(w*.5-.11),sz=z+q*d*.413;
    m.box(x+(-.06+q*.28)*w,y+h*.76,z,.07,h*.25,d*.73,INK);
    m.box(x+q*.25*w,y+h*.61,z,.63,h*.04,d*.37,steel,.74);
    m.box(sx,y+h*.26,z,.25,.22*h,d,steel);
    m.box(sx,y+h*.47,z,.25,.12*h,d*.82,INK);
    for(const j of [-1,1]){
      m.box(x+(j*.133-.06)*w,y+.76*h,sz,w*.224,h*.26,.04,INK);
      const a=x+j*.33*w,b=z+q*d*.5,r=Math.min(.56,.31*h);
      m.rod(a,y+r,b-q*.32,a,y+r,b+q*.095,r,0x252625,9);
      for(let k=0;k<9;k++){
        const rim=(angle,frac)=>[a+Math.cos(angle)*r*frac,y+r+Math.sin(angle)*r*frac,b+q*.095];
        const u=k*q*2*Math.PI/9,v=(k+1)*q*2*Math.PI/9;
        m.face([...rim(u,.47),...rim(u,1),...rim(v,1),...rim(v,.47)],0x252625);
        m.face([...rim(u,0),...rim(u,.47),...rim(v,.47),...rim(v,0)],ZINC,.57);
      }
      m.box(sx,y+h*.5,z+j*d*.36,.28,.09*h,d*.14,q===1?0xadac8e:0xb23221);
    }
  }
}

function crane(m,x,z,side,h,lifting=false){
  const cx=AX[side],cz=AZ[side],steel=0xac612b,bar=0xed9832;
  function rod(a,y,b,u,v,w,r,col=bar) {
    m.rod(x+a*cx-b*cz,h+y,z+a*cz+b*cx,x+u*cx-w*cz,h+v,z+u*cz+w*cx,r,col,4);
  }
  for(let i of [-1,1]) {
    for(let j of [-1,1])rod(i*1.4,-h,j*1.4,i*1.4,6,j*1.4,.23,steel);
    for(let y=0;y<h;y+=4) {
      rod(-1.45,-y,i*1.4,1.45,-y-4,i*1.4,.15);
      rod(i*1.4,-y,-1.45,i*1.4,-y-4,1.45,.15);
    }
    rod(1.4,6,i*1.4,32,1.3,0,.115,INK);rod(-1.4,6,i*1.4,-12,1.3,0,.115,INK);
  }
  m.box(x,h-1.5,z,5,3,5,bar);m.box(x,h-.75,z,5.1,1.3,5.1,INK);
  for(let j of [0,1.56])rod(-13,j,0,36,j,0,.23);
  for(let j=-13;j<36;j+=3.5)rod(j,0,0,j+3.5,1.56,0,.14);
  rod(26,0,0,26,-15,0,.09,INK);
  m.box(x+26*cx,h-15,z+26*cz,1.2,1.65,1.2,steel);
  if(lifting){
    for(const j of [-1,1])rod(26,-15,0,26+j*2.85,-19,0,.08,INK);
    wreck(m,{x:x+26*cx,z:z+26*cz,w:7.4,h:3.5,d:3.1},h-21.3,0xb44a34);
  }
  m.box(x-12*cx,h-1.1,z-12*cz,4.5,2.7,4.5,INK);
}

function perimeter(m,t,tags,rnd,arena) {
  const edge=arena?.edge??150;
  for(let s=0;s<4;s++){
    function point(u,d){return [AX[s]*u-AZ[s]*d,AZ[s]*u+AX[s]*d]}
    function beam(u,y,d,w,h,b,c,light=1){
      const [x,z]=point(u,d);
      m.box(x,y,z,s%2?b:w,h,s%2?w:b,c,light);
    }
    for(let i=0;i<20;i++){
      const p=i*15-142.5;
      if(!arena){
        const [x,z]=point(p,-149.96);
        beam(p,2,-150.55,15,4,1.1,0x4a5660);
        beam(p,4.13,-150.44,15,.25,1.44,INK);
        beam(p+.15,3.89,-149.71,14.4,.11,.14,GOLD,1.3);
        beam(p-7.2,2,-149.98,.6,4.6,1.44,ZINC);
        t.wall(x,2.35,z,14,1.8,0xffffff,s,1.05,.94,tags[i%3?'chev':'hazard']);
        // Mesh fencing extends above the solid retaining wall.
        for(let y of [4.91,6.23])beam(p,y,-150.6,15,.1,.12,INK);
        for(let j of [0,1,2])beam(p-7.25+j*5,5.1,-150.6,.1,2.5,.1,INK);
      }
      // Distant industrial skyline with antennae and staggered upper floors.
      const height=7+Math.pow(rnd(),1.8)*49, dist=-edge-35-rnd()*61;
      const width=13+rnd()*19, front=dist+12;
      const col=[0x425867,0x3d5260,0x6a6466,0x43505e][i%4];
      beam(p*1.39,height/2,dist,width,height,24,col);
      beam(p*1.39,height,dist,width*.65,height*.28,18,col,.81);
      if(i%3===1)beam(p*1.39,height+6,dist,.42,11,.44,INK);
      if(height>29)for(let k=16;k<height;k+=4){
        const [x,z]=point(p*1.39,front+.03);
        m.wall(x,k,z,width*.88,1.73,0x162f41,s);
      }
      if((i+s)%5===2 && Math.abs(p)<edge){
        beam(p,8.5,-edge-3.9,.29,17,.29,INK);
        beam(p,16.7,-edge-3.9,5.9,2.4,.39,INK);
        for(let q=-2;q<=2;q++)beam(p+q,16.7,-edge-3.6,.86,1.8,.24,GLOW,1.9);
      }
    }
  }
  if(arena?.layout==='salvage')crane(m,10,-edge-3.5,2,35,true);
  else crane(m,.57*edge,-edge-13,2,33);
  crane(m,edge+19,-.3*edge,1,47);
  crane(m,-edge-18,-.63*edge,1,32);crane(m,-.16*edge,edge+13,0,46);
}

export function buildCity(scene,blocks,arena=null) {
  const rnd=seeded(435), {tags,map}=makeAtlas();
  const yard=arena?.layout==='salvage';
  // RGB tints of Crash Crew's six corrugated containers.
  const paintwork=[0xdb4533,0x337abf,0xeda82e,0x40997a,0xe6e0d1,0xd96b29];
  sky(scene);
  streets(scene,blocks,arena);
  // A small number of sectors keeps whole blocks outside the view frustum
  // out of the vertex stage, including on the lower mobile quality setting.
  const sectors=Array.from({length:9},()=>[new Batch(),new Batch()]);
  const edge=new Batch(), edgeText=new Batch();
  perimeter(edge,edgeText,tags,rnd,arena);
  edge.bake(scene,'City perimeter');
  if(edgeText.idx.length)edgeText.bake(scene,'Chevrons',map);
  const scenery=blocks.slice();
  if(arena)for(let k=0;k<4;k++)for(let i=-3;i<=3;i++){
    // Cranes, shops, chimneys and towers beyond the outer fence.
    const radius=arena.edge+16+(i%2===0?8:0);
    const axis=arena.edge*i/3;
    if((k+i+2)%3===0)continue;
    if(yard&&i%2===0){
      scenery.push({x:AX[k]*axis+AZ[k]*radius,z:AZ[k]*axis-AX[k]*radius,
        w:k%2?6.4:16,d:k%2?16:6.4,h:12.8,style:4,cargo:true,paint:(i+k+6)%6,layers:4});
      continue;
    }
    scenery.push({x:AX[k]*axis+AZ[k]*radius,z:AZ[k]*axis-AX[k]*radius,
      w:22,d:22,h:11+Math.floor(27*rnd()),style:Math.floor(4*rnd()),outside:true,facing:k});
  }
  scenery.forEach((block,id)=>{
    const sector=Math.min(2,Math.max(0,Math.floor((block.x+150)/100)))+3*Math.min(2,Math.max(0,Math.floor((block.z+150)/100)));
    const [m,t]=sectors[sector];
    if(block.wreck){
      const {x,z,w,d,h}=block;
      wreck(m,{x,z,w,d,h:h*.48},0,id%2?0x783a2b:0x506371);
      wreck(m,{x:x+w*.037,z:z-d*.035,w:w*.85,d:d*.87,h:h*.52},h*.48,id%2?0x647268:0x9e4a33);
      for(const q of [-1,1])m.box(x+w*q*.18,h*.5,z,.11,h+.028,d+.07,0xb88c4a);
    }else if(block.platform){
      const {w,d,h}=block;
      m.box(0,h/2,0,w,h,d,0x95968e,1,.56);
      m.top(0,h+.02,0,w-.4,d-.4,0x777c77);
      for(let side=0;side<4;side++){
        const x=-AZ[side]*(w*.5+.05),z=AX[side]*(d*.5+.05);
        t.wall(x,h*.55,z,w-.21,.53*h,0xffffff,side,1,.91,tags.hazard);
        m.wall(x,h-.2,z,w,.32,INK,side);
      }
      for(const q of [-1,1]){
        m.top(q*(w/2-.62),h+.036,0,.27,d-.9,GOLD);
        m.top(0,h+.036,q*(d/2-.62),w-.9,.27,GOLD);
      }
      m.top(0,h+.038,0,w*.43,d*.43,INK);
      m.top(0,h+.04,0,w*.4,d*.4,0x626865);
      for(let q of [-1,1])m.top(q*w*.094,h+.055,0,.066*w,.26*d,GLOW);
      m.top(0,h+.055,0,.2*w,.06*d,GLOW);
    }else if(block.cargo){
      // Ribbed steel cargo decks. The rails lie fully below the top plane.
      const {x,z,w,d,h}=block;
      const paint=paintwork[block.paint]??[0xb84925,0x346985,0xb67b2a,0x236769][id%4];
      m.box(x,h*.5,z,w,h,d,paint,1,.53);
      for(let sign of [-1,1]){
        for(let j=1;j<w-.2;j+=.64)
          m.box(x-w/2+j,h*.5,z+sign*d/2,.21,h-.26,.1,paint,1.18);
        for(let j=1;j<d-.2;j+=.64)
          m.box(x+sign*w/2,h*.5,z-d/2+j,.1,h-.26,.21,paint,1.18);
        t.wall(x,h*(block.layers>1?.75:.54),z+sign*(d*.5+.09),Math.min(8,w*.84),Math.min(h*.62,2.3),0xffffff,sign>0?0:2,1,.95,tags['sign'+(id%8)]);
        t.wall(x+sign*(w*.5+.09),h*.48,z,Math.min(7,d*.81),.8,0xffffff,sign>0?3:1,1,.95,tags.chev);
        m.box(x,h-.12,z+sign*d/2,w,.24,.16,INK);
        m.box(x+sign*w/2,h-.12,z,.16,.24,d,INK);
        m.top(x,h+.019,z+sign*(d/2-.52),w-.68,.23,GOLD);
        m.top(x+sign*(w/2-.52),h+.02,z,.23,d-.68,GOLD);
      }
      if(block.pair)m.box(x,h*.5,z,.23,h,d+.21,INK);
      for(let q=1;q<(block.layers||1);q++)m.box(x,q*3.2,z,w+.21,.26,d+.21,INK);
      m.box(x,.11,z,w+.24,.22,d+.24,INK);
      m.top(x,h+.012,z,w-.5,d-.5,0x394a56);
    }else if(block.style===4) {
      const {x,z,w,h,d}=block;
      m.box(x,h*.5,z,w,h,d,0x70747c,1,.56);
      m.box(x,h+.035,z,w+.11,.12,d+.11,0xbec5bd);
      m.box(x,.22,z,w+.15,.44,d+.13,INK);
      for(let sign of [-1,1]){
        t.wall(x,h*.6,z+sign*(d*.5+.02),w-.12,h*.55,0xffffff,sign>0?0:2,1,.95,tags.hazard);
        m.box(x+sign*w*.39,h+.133,z,.43,.13,1.44,GLOW,1.7);
      }
    } else {
      structure(block,id,m,t,tags,rnd,!!arena&&!block.outside);
    }
  });
  for(const [m,t] of sectors) {
    if(m.idx.length)m.bake(scene,'Foundry infrastructure');
    if(t.idx.length)t.bake(scene,'Factory facades',map);
  }
}
