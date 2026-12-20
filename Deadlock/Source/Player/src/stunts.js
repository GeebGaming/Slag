import * as T from 'three';

// Each ring is downstream of its ramp. Score by crossing its plane, never
// by hovering in the trigger volume, and allow a different return line.
export function gatesFor(arena){
    const gates=[];
    if(!arena.gates)return gates;
    for(const r of arena.ramps){
        const dx=Math.sin(r.a),dz=-Math.cos(r.a),dist=r.d*.5+11;
        const x=r.x+dx*dist,z=r.z+dz*dist,y=r.h+5.6;
        if(Math.max(Math.abs(x),Math.abs(z))>arena.edge-arena.bank-4.5)continue;
        if(arena.blocks.some(b=>Math.abs(x-b.x)<b.w/2+4&&Math.abs(z-b.z)<b.d/2+4&&b.h>y-4))continue;
        if(gates.some(g=>Math.hypot(x-g.x,z-g.z)<10))continue;
        gates.push({dx,dz,x,y,z,a:r.a,r:4.35,cooldown:0,side:null});
    }
    return gates;
}
export function cross(g,p,time){
    const x=p.x-g.x,z=p.z-g.z;
    const old=g.side;
    g.side=x*g.dx+z*g.dz;
    if(old===null||g.cooldown>time||old*g.side>0||old===g.side||p.grounded)return false;
    if(Math.hypot(x*g.dz-z*g.dx,p.y+1-g.y)>g.r+.16)return false;
    g.cooldown=time+10;return true;
}
export class Stunts{
    constructor(scene,arena){
        this.group=new T.Group();scene.add(this.group);
        this.gates=gatesFor(arena);this.total=0;this.best=0;
        if(!this.gates.length)return;
        this.assets=[];
        const keep=v=>{this.assets.push(v);return v};
        const make=(r,w,l=2*Math.PI)=>keep(new T.TorusGeometry(r,w,6,64,l));
        const bronze=keep(new T.MeshStandardMaterial({color:0x624023,roughness:.4}));
        const light=keep(new T.MeshBasicMaterial({color:0xffcd47, fog:false}));
        const chalk=keep(new T.MeshBasicMaterial({color:0xfff6cf}));
        const rim=make(4.48,.148),inner=make(4.33,.104),marks=make(4.59,.112,.58);
        for(const g of this.gates){
            const root=g.mesh=new T.Group();root.position.set(g.x,g.y,g.z);root.rotation.y=-g.a;
            this.group.add(root);
            root.add(new T.Mesh(rim,bronze),new T.Mesh(inner,light));
            for(let i=0;i<4;i++){
                const mark=new T.Mesh(marks,chalk);mark.rotation.z=Math.PI*.5*i-.29;root.add(mark);
            }
        }
    }
    update(p,time){
        this.best=Math.max(this.best,p.airTime||0);
        for(const g of this.gates){
            const remain=g.cooldown-time;
            if(cross(g,p,time)){this.total++;g.mesh.visible=false;return true}
            g.mesh.visible=remain<=0;
            if(g.mesh.visible)g.mesh.rotation.z=time*.33;
        }
        return false;
    }
    dispose(){
        this.group.removeFromParent();for(const a of this.assets||[])a.dispose();
    }
}
