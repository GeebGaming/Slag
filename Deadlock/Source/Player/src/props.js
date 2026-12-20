// Roadside salvage and demolition targets. These are deliberately separate
// from the permanent road graph so the shortcut opens as soon as a prop breaks.
import * as T from 'three';
import {kickOff} from './flight.js';

const PI=Math.PI, both=[-1,1], clamp=(v,a,b)=>Math.max(a,Math.min(v,b));
const steel=0x89949a, iron=0x293039, tire=0x121a25, yellow=0xffb719,
    red=0xe0321e, white=0xfff3cd, glass=0x234356, blue=0x257d90;
const types={
    depot:{r:1.73,h:5.1,hp:130,blast:11,power:45,force:10},
    barrel:{r:.53,h:1.36,hp:8,blast:8,power:34,force:9},
    crate:{w:.88,d:.88,h:1.72,hp:3},
    van:{w:1.23,d:2.72,h:2.69,hp:32,blast:5,power:14,force:5}
};

// Build one faceted, vertex-coloured mesh per prop type. The warning stripe
// follows the circumference, with slanted seams across consecutive facets.
function model(kind){
    const xyz=[],rgb=[],v=new T.Vector3(),mat=new T.Matrix4(),color=new T.Color();
    function append(g,c,x,y,z,rx=0,ry=0,rz=0){
        mat.makeRotationFromEuler(new T.Euler(rx,ry,rz)).setPosition(x,y,z);
        color.set(c);
        const pos=g.attributes.position;
        for(let j=0;j<g.index.count;j++){
            v.fromBufferAttribute(pos,g.index.getX(j)).applyMatrix4(mat);
            xyz.push(v.x,v.y,v.z);rgb.push(color.r,color.g,color.b);
        }
        g.dispose();
    }
    function box(c,x,y,z,w,h,d,...a){append(new T.BoxGeometry(w,h,d),c,x,y,z,...a)}
    function drum(c,x,y,z,r,h,top=r,n=12,rz=0){append(new T.CylinderGeometry(top,r,h,n),c,x,y,z,0,0,rz)}
    if(kind==='depot'||kind==='barrel'){
        const big=kind==='depot',r=big?1.7:.51,h=big?4.4:1.35,n=big?24:20;
        drum(iron,-.13,.014,.2,r*1.34,.022,undefined,n);
        drum(red,0,h/2,0,r,h,r,n);
        for(const s of both){
            drum(iron,0,h*(.5+s*.461),0,r*1.04,.067*h,r*1.04,n);
            drum(steel,0,h*(.5+s*.451),0,r*1.045,.019*h,r*1.045,n);
            drum(white,0,h*(.5+s*.121),0,r*1.009,.026*h,r*1.009,n);
        }
        for(let i=0;i<n;i++){
            color.set(i%2?yellow:tire);
            for(const j of [0,1,2,0,2,3]){
                const top=j>=2;
                const a=2*PI*(i+(j===1||j===2?1:0)+(top?.51:0))/n;
                xyz.push(r*1.042*Math.sin(a),h*(top?.611:.389),r*1.042*Math.cos(a));
                rgb.push(color.r,color.g,color.b);
            }
        }
        if(big){
            drum(0xbc281c,0,4.7,0,r,.6,.83,n);
            drum(iron,0,5.045,0,.76,.125);
            drum(0xff6b19,0,5.27,0,.32,.36);
            drum(white,0,5.465,0,.25,.055);
            // Access ladder, pressure line, and a warning diamond on each flank.
            for(const s of both){
                box(steel,s*.34,2.56,1.775,.072,4.98,.073);
                box(white,s*1.71,3.49,0,.086,.88,.88,PI/4);
                box(iron,s*1.763,3.56,0,.048,.435,.119);
                box(iron,s*1.763,3.19,0,.048,.115,.119);
            }
            for(let i=0;i<11;i++)box(iron,0,.38+i*.42,1.788,.68,.081,.081);
            drum(steel,0,2,-1.79,.125,3.8);
            box(iron,0,3.93,-1.74,.32,.27,.52);
            for(let i=0;i<4;i++)drum(iron,0,.43+.98*i,-1.79,.165,.092);
        }else{
            drum(0xae2f22,0,1.36,0,.44,.035);
            drum(steel,-.23,1.397,.14,.091,.046);
        }
    }else if(kind==='crate'){
        box(tire,-.12,.016,.15,2.08,.019,2.06);
        box(0xbc7435,0,.85,0,1.66,1.65,1.66);
        for(const s of both){
            box(iron,0,.86+.77*s,0,1.76,.143,1.76);
            for(const k of both){
                box(0xf6b154,s*.755,.86,k*.755,.195,1.405,.195);
                box(iron,k*.55,.86,s*.841,.086,1.474,.024);
                box(iron,s*.841,.86,k*.55,.024,1.474,.086);
            }
            // Medical crosses on the sides, salvage diamond on top.
            box(blue,.857*s,.86,0,.035,.81,.81);
            box(white,.883*s,.86,0,.023,.631,.182);
            box(white,.883*s,.86,0,.023,.182,.631);
            box(blue,0,.86,.857*s,.81,.81,.035);
            box(white,0,.86,.883*s,.631,.182,.023);
            box(white,0,.86,.883*s,.182,.631,.023);
            box(iron,s*.55,1.691,0,.086,.048,1.72);
        }
        box(yellow,0,1.696,0,.56,.051,.56,0,PI/4);
    }else{
        // Two-tone, parked delivery van. Cargo doors, side vents and hazard
        // reflectors distinguish it from a live player's armed hauler.
        box(tire,-.17,.015,.28,2.7,.025,5.69);
        box(iron,0,.65,0,2.36,.47,5.43);
        box(blue,0,1.08,0,2.38,.77,5.25);
        box(white,0,1.923,.811,2.34,1.47,3.59);
        box(glass,0,1.78,-1.535,2.224,.84,1.399);
        box(white,0,2.25,-1.52,2.31,.154,1.496);
        box(iron,0,.957,-2.654,1.184,.434,.104);
        box(iron,0,1.77,2.63,.067,1.62,.061);
        for(const s of both){
            box(steel,0,.53,2.72*s,2.44,.205,.121);
            box(white,s*.857,1.008,-2.668,.436,.258,.121);
            box(red,s*.997,.932,2.674,.226,.435,.086);
            box(white,s*1.105,1.789,-2.155,.119,.826,.128);
            box(iron,s*1.206,1.342,-1.233,.037,.074,.354);
            for(let i=0;i<3;i++)box(blue,s*1.185,1.777,.432+i*.508,.043,.65,.317,.43);
            box(yellow,s*1.207,.948,.39,.044,.112,1.668);
            box(iron,s*.17,1.432,2.633,.178,.077,.087);
            for(const k of both){
                drum(tire,s*1.094,.47,k*1.693,.478,.348,.478,12,PI/2);
                drum(steel,s*1.276,.47,k*1.693,.263,.046,.263,12,PI/2);
                drum(iron,s*1.302,.47,k*1.693,.122,.042,.122,8,PI/2);
            }
        }
        for(let i=0;i<3;i++){
            box(steel,0,.852+i*.119,-2.716,1.067,.048,.027);
            box(steel,0,2.679,-.56+i*1.375,2.26,.097,.138);
        }
    }
    const geometry=new T.BufferGeometry();
    geometry.setAttribute('position',new T.Float32BufferAttribute(xyz,3));
    geometry.setAttribute('color',new T.Float32BufferAttribute(rgb,3));
    geometry.computeVertexNormals();
    return geometry;
}

// Use the actual lane widths and ramp footprints, including the run-up and
// landing area. Seed each round so a replay has the same props on every device.
function populate(b,goal){
    const {arena:a}=b,lim=a.edge-a.bank;
    const placed=[],slots=[],reserved=[];
    let seed=b.round.number*271+lim;
    function random(){seed=(Math.imul(1664525,seed)+1013904223)>>>0;return seed/4294967296}
    function spawn(kind,x,z,turn=0){
        const spec=types[kind],swap=turn%2===1;
        const hp=kind==='depot'?Math.round(spec.hp*(1+.07*(b.round.number-1))):spec.hp;
        placed.push({...spec,kind,x,z,y:0,vx:0,vy:0,vz:0,turn,hp,maxHp:hp,
            w:spec.r||(swap?spec.d:spec.w),d:spec.r||(swap?spec.w:spec.d),
            lastRam:-1,flash:0});
    }
    for(let x=4-lim;x<=lim-4;x+=4)for(let z=4-lim;z<=lim-4;z+=4){
        // A conservative open square doubles as a safe turning margin.
        let room=Math.min(lim-Math.abs(x),lim-Math.abs(z))-1;
        for(const r of b.bounds)room=Math.min(room,Math.max(r.left-x,x-r.right,r.top-z,z-r.bottom)-.8);
        if(room<1.35)continue;
        for(const r of b.ramps){
            const dx=x-r.x,dz=z-r.z;
            room=Math.min(room,Math.max(Math.abs(dx*r.cos+dz*r.sin)-r.w/2-1,
                Math.abs(dx*r.sin-dz*r.cos)-r.d/2-12));
        }
        if(room<1.35)continue;
        for(const s of a.spawns)room=Math.min(room,Math.hypot(x-s.x,z-s.z)-9);
        for(const p of a.pads)room=Math.min(room,Math.hypot(x-p.x,z-p.z)-p.r-1.5);
        for(const p of b.pickups)room=Math.min(room,Math.hypot(x-p.x,z-p.z)-2.65);
        if(room>=1.35)slots.push({x,z,room,rank:random()});
    }
    slots.sort((u,v)=>u.rank-v.rank);
    function choose(need,space,farthest=false){
        let best,score=0;
        for(const p of slots){
            if(p.room<need)continue;
            let gap=Math.hypot(p.x-b.cars[0].x,p.z-b.cars[0].z);
            for(const q of reserved)gap=Math.min(gap,Math.hypot(q.x-p.x,q.z-p.z)-q.space);
            if(gap<space)continue;
            if(!farthest){best=p;break}
            // Favour distinct streets over the same three perimeter corners.
            const inside=Math.min(1,(1.27-Math.max(Math.abs(p.x),Math.abs(p.z))/lim)/.58);
            const rating=gap*inside*(.8+.4*p.rank);
            if(rating>score){score=rating;best=p}
        }
        if(best)reserved.push({...best,space});
        return best;
    }
    if(goal==='demo')for(let i=0;i<3;i++){
        const p=choose(4.2,15,true)||choose(2.6,10,true);
        if(p)spawn('depot',p.x,p.z,i);
    }
    const scale=Math.round(lim/32);
    for(let i=0;i<scale;i++){
        const p=choose(3.1,6);
        if(p)spawn('van',p.x,p.z,Math.floor(random()*4));
    }
    for(let i=0;i<scale*3;i++){
        const p=choose(1.35,3.3);
        if(p)spawn('crate',p.x,p.z);
        const q=choose(1.35,5.5);
        if(!q)continue;
        const pair=i%3!==1,dx=pair&&i%2?.653:0,dz=pair&&!(i%2)?.653:0;
        spawn('barrel',q.x+dx,q.z+dz);
        if(pair)spawn('barrel',q.x-dx,q.z-dz);
    }
    return placed;
}

// Exact finite-cylinder and box intersection, clipped to the first wall or
// vehicle that the combat solver found. Mortars also use the vertical slab.
function ray(p,x,y,z,dx,dy,dz,limit,radius){
    let near=0,far=limit;
    x-=p.x;z-=p.z;
    const iy=1/(dy||1e-12);
    const u=(-radius-y)*iy,v=(p.h+radius-y)*iy;
    near=Math.max(near,Math.min(u,v));far=Math.min(far,Math.max(u,v));
    if(near>far)return Infinity;
    if(p.r){
        const a=dx*dx+dz*dz,b=x*dx+z*dz,c=x*x+z*z-(p.r+radius)**2;
        if(a<1e-12)return c<=0?near:Infinity;
        const h=b*b-a*c;
        if(h<0)return Infinity;
        const root=Math.sqrt(h);
        near=Math.max(near,(-b-root)/a);far=Math.min(far,(-b+root)/a);
    }else{
        const ix=1/(dx||1e-12),iz=1/(dz||1e-12);
        const a=(-p.w-radius-x)*ix,b=(p.w+radius-x)*ix;
        const c=(-p.d-radius-z)*iz,d=(p.d+radius-z)*iz;
        near=Math.max(near,Math.min(a,b),Math.min(c,d));
        far=Math.min(far,Math.max(a,b),Math.max(c,d));
    }
    return near<=far?near:Infinity;
}

const mat=new T.Matrix4(),tint=new T.Color();
function visual(p){
    if(p.hp<=0)mat.makeScale(0,0,0);
    else mat.makeRotationY(p.turn*PI/2).setPosition(p.x,0,p.z);
    const brightness=p.hp/p.maxHp*.36+.64;
    if(p.flash>0)tint.setRGB(2.4,1.58,.94);
    else tint.setScalar(brightness);
    p.mesh.setMatrixAt(p.slot,mat);
    p.mesh.setColorAt(p.slot,tint);
    p.mesh.instanceMatrix.needsUpdate=true;
    p.mesh.instanceColor.needsUpdate=true;
}

export class Props {
    constructor(scene,battle,goal){
        this.battle=battle;
        battle.props=this;
        this.items=populate(battle,goal);
        this.depots=this.items.filter(p=>p.kind==='depot');
        this.group=new T.Group();
        this.material=new T.MeshPhongMaterial({vertexColors:true,flatShading:true,shininess:19});
        for(const kind of Object.keys(types)){
            const list=this.items.filter(p=>p.kind===kind);
            if(!list.length)continue;
            const mesh=new T.InstancedMesh(model(kind),this.material,list.length);
            mesh.name=kind;
            this.group.add(mesh);
            list.forEach((p,i)=>{p.mesh=mesh;p.slot=i;visual(p)});
        }
        scene.add(this.group);
    }
    get left(){return this.depots.length}
    trace(x,y,z,dx,dy,dz,maxD,radius=0){
        if(y>5.15+radius&&y+dy*maxD>5.15+radius)return null;
        let prop=null,d=maxD;
        for(const p of this.items){
            if(p.hp<=0||Math.abs(p.x-x)>p.w+radius+d||Math.abs(p.z-z)>p.d+radius+d)continue;
            const dist=ray(p,x,y,z,dx,dy,dz,d,radius);
            if(dist<d){prop=p;d=dist}
        }
        return prop?{prop,d}:null;
    }
    reward(p,owner,what,amount){
        if(!owner||owner.hp<=0)return;
        if(what==='repair')owner.hp=Math.min(owner.stats.hp,owner.hp+amount);
        this.battle.events.push({type:'pickup',x:p.x,y:1,z:p.z,id:owner.id,what,amount});
    }
    damage(p,owner,amount){
        const b=this.battle;
        if(p.hp<=0||!(amount>0)||(p.kind==='depot'&&owner?.team!==b.cars[0].team))return;
        p.hp=Math.max(0,p.hp-amount);
        p.flash=.095;
        visual(p);
        if(p.hp>0)return;
        if(p.kind==='crate'){
            b.events.push({type:'crash',x:p.x,y:.94,z:p.z,amount:7});
            if(owner&&owner.hp<owner.stats.hp*.77)this.reward(p,owner,'repair',23);
            else this.reward(p,owner,'scrap',8);
            return;
        }
        if(p.kind==='depot'){
            this.depots.splice(this.depots.indexOf(p),1);
            this.reward(p,owner,'scrap',9);
        }
        const e={type:'blast',x:p.x,y:.72,z:p.z,radius:p.blast,amount:p.power,owner};
        b.events.push(e);
        for(const c of b.cars){
            if(c.hp<=0||(owner&&owner!==c&&owner.team===c.team))continue;
            const x=c.x-p.x,y=c.y+1-e.y,z=c.z-p.z,d=Math.hypot(x,y,z);
            if(d>p.blast+1||!b.visible({...e,uy:-1},c))continue;
            const falloff=(1-.7*Math.max(0,d-1)/p.blast)*(c===owner?.3:1);
            const force=p.force*falloff*clamp(1600/c.stats.mass,.5,1.3);
            const push=force/Math.max(1,d);
            if(y*push+.55*force>4)kickOff(c);
            c.vx+=x*push;c.vy+=y*push+.55*force;c.vz+=z*push;
            b.damage(c,owner,p.power*falloff,e,'blast');
        }
    }
    contact(c,p){
        if(c.y>p.h+1.3||Math.abs(c.x-p.x)>p.w+2.3||Math.abs(c.z-p.z)>p.d+2.3)return;
        // Same two swept axle spheres as car combat. Ground traffic strikes
        // the sides, but a diving car can also land on the tank lid.
        for(const k of both){
            const x=c.x-p.x+c.fx*k*1.07,z=c.z-p.z+c.fz*k*1.07;
            const y=c.y+1+c.fy*k*1.07;
            let dx=x-clamp(x,-p.w,p.w),dz=z-clamp(z,-p.d,p.d);
            if(p.r){
                const scale=Math.max(0,1-p.r/Math.max(1e-5,Math.hypot(x,z)));
                dx=x*scale;dz=z*scale;
            }
            let dy=y-clamp(y,0,p.h);
            const d=Math.hypot(dx,dy,dz);
            if(d>=1.2)continue;
            if(d<1e-5){dx=1;dy=dz=0}
            else{dx/=d;dy/=d;dz/=d}
            const speed=-(c.vx*dx+c.vy*dy+c.vz*dz);
            if(p.kind==='crate')this.damage(p,c,99);
            else if(speed>5&&this.battle.time>p.lastRam+.32){
                p.lastRam=this.battle.time;
                this.battle.events.push({type:'crash',x:p.x,y:Math.min(p.h,y),z:p.z,amount:speed});
                this.damage(p,c,Math.max(8,speed*(p.kind==='depot'?1.65:2.45))*c.stats.ram);
            }
            if(!p.hp)return;
            const overlap=1.205-d;
            c.x+=dx*overlap;c.z+=dz*overlap;
            if(dy>0)c.y+=dy*overlap;
            if(speed>0){
                const impulse=speed*1.28;
                c.vx+=dx*impulse;c.vy+=dy*impulse;c.vz+=dz*impulse;
            }
        }
    }
    update(dt){
        const b=this.battle;
        for(const p of this.items){
            if(!p.hp)continue;
            if(p.flash>0){
                p.flash=Math.max(0,p.flash-dt);
                if(!p.flash)visual(p);
            }
            for(const c of b.cars){
                if(c.hp>0)this.contact(c,p);
                if(!p.hp)break;
            }
        }
        // Process the events appended by detonations too. Each tank clears
        // its HP before emitting a blast, so a chain can never feed back.
        for(const e of b.events){
            if((e.type!=='blast'&&e.type!=='shockwave')||!(e.amount>0))continue;
            for(const p of this.items){
                if(!p.hp)continue;
                const x=Math.max(0,Math.abs(e.x-p.x)-p.w),z=Math.max(0,Math.abs(e.z-p.z)-p.d);
                const y=Math.max(0,e.y-p.h);
                if(x*x+y*y+z*z>e.radius**2||!b.visible({...e,uy:-1},p))continue;
                this.damage(p,e.owner,e.amount);
            }
        }
    }
    dispose(){
        if(this.battle.props===this)this.battle.props=null;
        this.group.removeFromParent();
        for(const m of this.group.children){m.geometry.dispose();m.dispose()}
        this.material.dispose();this.group.clear();
        this.items.length=this.depots.length=0;
    }
}
