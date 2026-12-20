// Shared low-poly coachwork, articulated hardware, debris and road effects.
// Distances are metres. In the exported Blender meshes the nose is +Z.
import * as T from 'three';
import { bodies } from './data.js';

const PI = Math.PI, TAU = PI * 2, sides = [-1,1];
const iron = 0x252834, dark = 0x111620, steel = 0x8f999b, brass = 0xffb831, bone = 0xffefcf;
const vec = new T.Vector3(), tint = new T.Color(), transform = new T.Matrix4();
const up=new T.Vector3(0,1,0), tangent=new T.Vector3(), right=new T.Vector3();
const localInverse=new T.Quaternion(), localPoint=new T.Vector3();
const clamp=(v,min,max)=>Math.max(min,Math.min(max,v));

// The physics solver rotates about the chassis centre, one metre above the
// wheel contact plane. Use that pivot for every emission point as well.
function point(c,x,y,z){
    localPoint.set(x,y-1,z);
    if(c.q) localPoint.applyQuaternion(c.q);
    else localPoint.applyAxisAngle(up,-(c.a||0));
    localPoint.x+=c.x;localPoint.y+=(c.y||0)+1;localPoint.z+=c.z;
    return localPoint;
}
const cube = new T.BoxGeometry().toNonIndexed().getAttribute('position').array;
const spindle = new T.CylinderGeometry(1,1,1,12).toNonIndexed().getAttribute('position').array;
const octagon = new T.CylinderGeometry(1,1,1,8).toNonIndexed().getAttribute('position').array;
const coat = new T.MeshPhongMaterial({vertexColors:true, shininess:34, specular:0x4a4850});
const struck = coat.clone();
struck.emissive.setHex(0x6f2b10);
const rubber = new T.MeshPhongMaterial({vertexColors:true, shininess:17, specular:0x222531});
const glow = new T.MeshBasicMaterial({vertexColors:true, toneMapped:false});
const burnt = new T.MeshLambertMaterial({color:0x2b2630, emissive:0x170702});

// Combine rigid parts into a single draw per moving piece. Components have
// face normals and baked edge/underbody colour for the miniature metal look.
class Parts {
    constructor(){ this.xyz = []; this.rgb = []; }
    part(shape, color, x,y,z, dx,dy,dz, pitch=0,yaw=0,roll=0){
        transform.makeRotationFromEuler(new T.Euler(pitch,yaw,roll));
        transform.scale(vec.set(dx,dy,dz));
        transform.setPosition(x,y,z);
        tint.set(color);
        for(let i=0;i<shape.length;i+=3){
            vec.fromArray(shape,i).applyMatrix4(transform);
            this.xyz.push(vec.x,vec.y,vec.z);
            this.rgb.push(tint.r,tint.g,tint.b);
        }
        return this;
    }
    box(...args){ return this.part(cube,...args); }
    cyl(...args){ return this.part(spindle,...args); }
    oct(...args){ return this.part(octagon,...args); }
    bake(){
        const g = new T.BufferGeometry();
        g.setAttribute('position', new T.Float32BufferAttribute(this.xyz,3));
        g.setAttribute('color', new T.Float32BufferAttribute(this.rgb,3));
        g.computeVertexNormals();
        g.computeBoundingSphere();
        return g;
    }
}

function coach(model, paint){
    const p = new Parts();
    const {xyz,tri,paint:indices} = bodies[model];
    const palette = [paint,iron,0x253843,steel,bone,0xe33122,brass].map(n=>new T.Color(n));
    const sky = new T.Color(0x6493af), ink = new T.Color(0x0b1725);
    for(let k=0;k<indices.length;++k){
        const slot = indices[k];
        // Reflect Z and reverse winding together so the body stays front-facing.
        for(let i=2;i>=0;i--){
            const ix = tri[k*3+i]*3;
            const y = xyz[ix+1];
            p.xyz.push(xyz[ix],y,-xyz[ix+2]);
            tint.copy(palette[slot]);
            if(slot===2) tint.copy(ink).lerp(sky, Math.min(1,Math.max(0,(y-1.24)*1.5)));
            else tint.multiplyScalar(Math.min(1,Math.max(.42,(y-.21)*1.02)));
            p.rgb.push(tint.r,tint.g,tint.b);
        }
    }
    // Belly pan, driveline and dampers show when the driver air rolls.
    p.box(iron,0,.31,0,1.69,.115,3.68);
    p.box(dark,0,.239,.05,1.24,.064,2.16);
    p.box(steel,0,.195,0,.146,.07,2.94);
    for(const s of sides){
        p.box(dark,0,.342,s*1.5,2.15,.159,.132);
        p.box(steel,0,.238,s*1.5,.476,.13,.3);
        p.box(paint,.705*s,.218,0,.095,.084,2.24);
        for(let i=0;i<6;i++) p.box(i===1?brass:0x424e59,.359*s,.189,i*.308-.789,.388,.048,.13);
    }
    // Rock sliders, bumper mounts, rally badges and tailpipes.
    for(const s of sides){
        p.cyl(dark, s*.627,.495,2.269, .125,.27,.125,PI/2);
        p.cyl(steel,s*.627,.495,2.35,.13,.102,.13,PI/2);
        p.cyl(0x090e15,s*.627,.495,2.403,.101,.011,.101,PI/2);
        p.box(dark,s*1.008,.487,0,.145,.099,1.92);
        p.box(brass,s*1.073,.56,-.65,.025,.044,.32);
        for(const z of sides){
            p.box(iron,s*.932,.594,2.229*z,.196,.278,.069);
            p.box(steel,s*.932,.647,2.27*z,.099,.078,.016);
            p.box(paint,s*.917,.509,2.274*z,.199,.031,.026);
            p.box(dark,s*1.039,.39,z*.955,.393,.438,.061);
        }
        // Twin contrasting slashes on each rear arch.
        for(let i=0;i<2;i++) p.box(i===0 ? bone : dark, s*1.119,1.125,1.48+i*.128,.008,.117,.079,.42);
        if(model!==1){
            // Numbered door plates. Seven segments in each stencil keep the
            // digits sharp at oblique angles without loading a typeface.
            const stencil=['abcdef','bc','abged','abcdg','bcfg','acdfg'];
            const x=model===0?1.045:model===2?1.041:1.086;
            const h=model===0?.981:1.041;
            p.box(dark,s*x,h,.034,.033,.277,.426);
            for(const [i,glyph] of [stencil[0],stencil[model+1]].entries()){
                for(const id of glyph){
                    const v='bcfe'.includes(id);
                    const y=v?('bf'.includes(id)?.048:-.048):id==='a'?.096:id==='d'?-.096:0;
                    const z=v?('bc'.includes(id)?-.054:.054):0;
                    p.box(bone,s*(x+.019),h+y,.034+s*(z+.088-i*.176),.009,v?.092:.037,v?.037:.125);
                }
            }
        }
        if(model===0){
            p.box(dark,s*1.044,.803,-.107,.028,.060,1.73);
            p.box(bone,s*1.06,.841,.48,.01,.018,.71);
            p.box(iron,s*.736,1.228,-1.84,.118,.055,.065,-.3);
            p.box(paint,s*.781,1.549,2,.34,.063,.173);
        }
        if(model===1){
            p.cyl(dark,s*.75,1.282,.876,.046,.788,.046,.53);
            p.box(steel,s*.81,.646,-.1,.134,.098,1.36);
        }
        if(model===2){
            p.box(iron,s*.47,1.35,1.51,.59,.237,.71);
            p.box(steel,s*.47,1.47,1.51,.63,.05,.733);
            for(const k of sides) p.box(brass,s*.47+.152*k,1.41,1.51,.067,.186,.764);
        }
        if(model===3){
            p.box(dark,s*.888,1.25,2.172,.099,1.27,.142);
            p.box(steel,s*.888,1.813,2.182,.116,.04,.17);
        }
        if(model===4){
            p.cyl(steel,s*.935,1.97,.75,.105,.524,.105);
            p.cyl(dark,s*.935,2.228,.75,.08,.04,.08);
            p.box(brass,s*.946,.775,-2.269,.067,.46,.044);
        }
    }
    if(model===1||model===3||model===4){
        const y = model===4?1.908:1.84, z = [0,-.28,0,-.615,-1.632][model];
        p.box(dark,0,y,z,1.322,.196,.155);
        for(let i=-3;i<=3;i++) p.box(bone,i*.174,y,z-.082,.142,.113,.054);
    }
    if(model===2||model===3||model===4){
        p.box(steel,0,.742,-2.327,1.66,.082,.117);
        for(const s of sides) p.box(iron,s*.47,.798,-2.31,.115,.569,.126,.139);
        p.box(iron,0,1.092,-2.367,1.064,.092,.123);
    }
    return p.bake();
}

function wheel(){
    const p = new Parts();
    // Axis is X. The detailed face points outward (+X before mirroring).
    const disc = (x,r,w,c)=>p.cyl(c,x,0,0,r,w,r,0,0,-PI/2);
    disc(0,.461,.43,0x181a23);
    disc(0,.478,.357,0x1b1e25);
    disc(.216,.348,.029,0x383b47);
    disc(.234,.318,.023,steel);
    disc(.244,.259,.023,dark);
    disc(.248,.138,.034,iron);
    disc(.269,.073,.028,brass);
    for(let i=0;i<18;i++){
        const a=i*TAU/18, y=Math.cos(a), z=Math.sin(a);
        p.box(i%2 ? 0x242832:0x1b2029,0,y*.465,z*.465,.44,.055,.104,a,0,0);
        if(i%3===0){
            p.box(0x727d83,.256,y*.19,z*.19,.034,.156,.071,a);
            p.box(steel,.28,y*.116,z*.116,.022,.033,.033,a);
        }
    }
    return p.bake();
}
const wheelGeometry = wheel();

function cannon(kind,paint,barrels){
    const p=new Parts();
    p.cyl(dark,0,.035,0,.493,.112,.493);
    p.cyl(steel,0,.106,0,.39,.066,.39);
    p.box(iron,0,.25,0,1.056,.327,.855);
    p.box(paint,0,.406,.014,.92,.091,.751);
    p.box(dark,0,.449,.129,.489,.077,.336);
    p.box(brass,0,.447,.306,.305,.032,.036);
    for(const s of sides){
        p.box(0x434954,s*.527,.24,-.06,.148,.488,.679);
        p.box(steel,s*.61,.25,-.071,.035,.183,.24);
        p.oct(dark,s*.638,.25,-.071,.065,.038,.065,0,0,PI/2);
        p.oct(steel,s*.66,.25,-.071,.031,.025,.031,0,0,PI/2);
        p.box(iron,s*.33,.248,.44,.221,.307,.095);
        p.box(paint,s*.33,.307,.493,.175,.077,.033);
        p.box(steel,s*.33,.169,.493,.157,.039,.033);
        p.box(0x364454,s*.478,.246,-.442,.185,.289,.131);
        p.box(brass,s*.478,.264,-.52,.076,.178,.046,0,0,-s*.35);
        p.box(paint,s*.48,.456,-.047,.228,.076,.698);
        p.box(dark,s*.48,.498,-.13,.174,.018,.056);
        p.box(dark,s*.48,.498,-.224,.174,.018,.056);
    }
    p.box(dark,0,.265,.437,.409,.247,.072);
    for(let i=-2;i<=2;i++) p.box(steel,i*.074,.272,.488,.034,.178,.062);
    const count=Math.min(3, Math.max(barrels,kind===5?3:kind===1?2:1));
    const length=kind===1?1.126:kind===5?1.42:1.54;
    for(let i=0;i<count;i++){
        const x=(i-.5*(count-1))*.273;
        const tube=(z,r,l,c)=>p.oct(c,x,.264,z,r,l,r,PI/2);
        tube(-.57,.129,.386,dark);
        tube(-.663,.137,.073,steel);
        tube(-length*.5,.09,length,iron);
        tube(-length+.15,.12,.298,0x556067);
        tube(-length+.033,.132,.079,dark);
        tube(-length-.006,.088,.019,0x080d12);
        for(let j=0;j<3;j++){
            p.box(dark,x,.377,-length+.096+j*.063,.068,.02,.028);
            p.box(dark,x,.264,-length+.096+j*.063,.249,.076,.028);
        }
    }
    return p.bake();
}

function equipment(car){
    const p=new Parts(), kit=car.kit || {};
    for(let index=0;index<5;++index){
        const tier = kit.armor?.[index] || 0;
        if(!tier || kit.integrity?.[index]<=0) continue;
        const plate=kit.integrity?.[index] < .4 ? 0x935642 : 0x687786;
        if(index<2){
            const z=index===0?-1:1;
            p.box(iron,0,.76,z*2.317,2.486,.52,.197);
            for(const s of sides){
                p.box(plate,s*.617,.758,z*2.411,1.154,.383,.066);
                for(let j=0;j<tier;j++) p.box(brass,s*(.358+.226*j),.735,z*2.451,.08,.301,.024,0,0,-s*.49);
            }
        }else if(index<4){
            const s=index===2?-1:1;
            p.box(iron,s*1.088,.856,0,.148,.636,1.832);
            p.box(plate,s*1.177,.876,0,.081,.514,1.624);
            for(let j=0;j<tier;j++) p.box(brass,s*1.224,.876,.473-.23*j,.051,.423,.118,.36);
        }else{
            for(const s of sides) p.box(plate,s*.69,1.852,.075,.252,.135,1.468);
        }
    }
    if(car.boss){
        p.box(dark,0,1.197,2.432,1.907,.65,.195);
        p.box(0xff1f11,0,1.192,2.54,1.738,.475,.033);
        for(let i=-2;i<=2;i++) p.box(0xffc49f,i*.279,1.192,2.564,.082,.346,.038,0,0,.45);
    }
    if(kit.secondary===2 || kit.secondary===3){
        const pod=kit.secondary===2;
        p.box(iron,0,1.654,1.263,.46,.827,.674);
        p.box(dark,0,2.035,1.263,1.411,.559,.82);
        p.box(steel,0,2.321,1.263,1.446,.066,.783);
        for(const s of sides) p.box(brass,s*.576,2.039,1.263,.085,.651,.906);
        for(let i=0;i<(pod?4:2);i++){
            const x=(i-(pod?1.5:.5))*(pod?.292:.555), r=pod?.125:.216;
            p.cyl(iron,x,2.036,1.231,r,.993,r,PI/2);
            p.cyl(0xff502e,x,2.036,1.231,r*.64,1.052,r*.64,PI/2);
        }
    }
    if(kit.secondary===4){
        p.box(iron,0,1.67,1.712,1.49,.461,.668);
        for(const x of [-.445,0,.445]) p.cyl(brass,x,1.791,1.782,.19,.285,.19);
    }
    return p.xyz.length ? p.bake() : null;
}

// Reuse two small textures. No image assets or additional texture requests.
function gradient(contact=false){
    const n=64, pixels=new Uint8Array(n*n*4);
    for(let y=0;y<n;y++) for(let x=0;x<n;x++){
        const u=Math.abs((x+.5)*2/n-1), v=Math.abs((y+.5)*2/n-1);
        const r=contact?Math.pow(u**4+v**4,.25):Math.hypot(u,v);
        const opacity=contact?Math.min(1,Math.max(0,2.72*(1-r)))**2:Math.max(0,1-r)**3;
        pixels.set([255,255,255,Math.round(opacity*255)],4*(y*n+x));
    }
    const t = new T.DataTexture(pixels,n,n);
    t.magFilter=t.minFilter=T.LinearFilter;
    t.needsUpdate=true;
    return t;
}
const radial=gradient(), footprint=gradient(true);
const contactMat=new T.MeshBasicMaterial({map:footprint,color:0x060917,transparent:true,opacity:.88,depthWrite:false});
const castMat=new T.MeshBasicMaterial({map:footprint,color:0x0d1421,transparent:true,opacity:.38,depthWrite:false});
const shadowPlane=new T.PlaneGeometry(1,1).rotateX(-PI/2);
function lightGeo(front){
    const positions=[],uv=[];
    for(const s of sides){
        for(const i of [0,1,2,0,2,3]){
            const x=i===0||i===3?0:1, y=i<2?0:1;
            positions.push(.704*s+(x-.5)*1.7,.957+(y-.5)*.857,front?-2.304:2.304);
            uv.push(x,y);
        }
    }
    const g=new T.BufferGeometry();
    g.setAttribute('position',new T.Float32BufferAttribute(positions,3));
    g.setAttribute('uv',new T.Float32BufferAttribute(uv,2));
    return g;
}
const frontLamps=lightGeo(true), tailLamps=lightGeo(false);
function lampMat(color,opacity){
    return new T.MeshBasicMaterial({map:radial,color,transparent:true,opacity,depthWrite:false,
        blending:T.AdditiveBlending,side:T.DoubleSide,toneMapped:false,forceSinglePass:true});
}
const headlights=lampMat(0xffe2a1,.93), running=lampMat(0xff1400,.67), brake=lampMat(0xff2104,1.7);
const jetsHalo=lampMat(0x22cbff,1.6);
const taper=new T.CylinderGeometry(.022,.19,1,10).toNonIndexed().getAttribute('position').array;
const boostGeo=(()=>{
    const p = new Parts();
    for(const s of sides){
        p.part(taper,0x3bcfff,.627*s,.495,.418,1,.84,1,PI/2);
        p.oct(0xeaffff,.627*s,.495,.211,.148,.422,.148,PI/2);
        p.part(taper,0x3581ff,.627*s,.495,1.03,.53,.854,.53,PI/2);
        p.oct(0x40efff,.627*s,.495,.606,.11,.22,.11,PI/2);
    }
    return p.bake();
})();
const flashGeo=(()=>{
    const p=new Parts();
    p.oct(0xff9b27,0,.264,-.283,.218,.551,.218,PI/2);
    p.oct(0xfff4a0,0,.264,-.202,.24,.377,.24,PI/2);
    p.box(0xffb510,0,.264,-.246,.098,.945,.101,0,0,.761);
    p.box(0xffe177,0,.264,-.246,.106,.801,.097,0,0,-.799);
    return p.bake();
})();

function add(parent,geometry,material,x=0,y=0,z=0){
    const mesh=new T.Mesh(geometry,material);
    mesh.position.set(x,y,z); parent.add(mesh); return mesh;
}

export function makeCar(model, color){
    const group=new T.Group();
    const pivot=new T.Group(), chassis=new T.Group(), frame=new T.Group();
    group.add(pivot);pivot.add(chassis);chassis.position.y=-1;chassis.add(frame);
    const cast=add(group,shadowPlane,castMat.clone());
    cast.scale.set(4.1,1,6.7);
    const base=add(group,shadowPlane,contactMat.clone());
    base.scale.set(3.68,1,6.32);
    const body=add(frame,coach(model,color),coat);
    const wheels=[];
    for(const z of sides) for(const s of sides){
        const tire=add(chassis,wheelGeometry,rubber,1.081*s,.481,1.5*z);
        if(s<0) tire.scale.x=-1;
        tire.rotation.order='YXZ';
        wheels.push(tire);
    }
    const lamps=add(frame,frontLamps,headlights);
    const tail=add(frame,tailLamps,running);
    const jets=add(frame,boostGeo,glow,0,0,2.398);
    jets.visible=false;
    const halo=add(jets,tailLamps,jetsHalo,0,-.462,-2.252);
    halo.scale.x=.892;
    const turret=add(frame,cannon(0,color,1),coat,0,1.938,0);
    const flare=add(turret,flashGeo,glow,0,0,-1.57);
    flare.visible=false;
    group.userData.rig={model,color,pivot,cast,base,frame,body,wheels,lamps,tail,jets,turret,flare,spin:0,
        gun:'0:1',plates:'',attachments:null,lastSpeed:0,squash:0,lastVy:0,grounded:true,spinSpeed:0};
    return group;
}

function shadows(r,c,a,y){
    const normal=c.surfaceNormal||up;
    const gap=carriedOnBank(c,y)?0:Math.max(0,y-(c.surfaceY||0));
    const softness=1/(1+gap*.24);
    if(c.grounded) tangent.set(0,0,1).applyQuaternion(r.pivot.quaternion);
    else tangent.set(-Math.sin(a),0,Math.cos(a));
    tangent.addScaledVector(normal,-tangent.dot(normal));
    if(tangent.lengthSq()<1e-5) tangent.set(normal.z,0,-normal.x);
    tangent.normalize();
    right.crossVectors(normal,tangent).normalize();
    r.base.quaternion.setFromRotationMatrix(transform.makeBasis(right,normal,tangent));
    r.cast.quaternion.copy(r.base.quaternion);
    if(carriedOnBank(c,y)) r.base.position.copy(normal).multiplyScalar(-.915);
    else r.base.position.set(0,-1.0-gap+(normal.y<.995?.083:.025),0);
    r.base.material.opacity=.88*softness;
    r.base.scale.set(3.68+(1-softness)*2,1,6.32+(1-softness)*2);
    r.cast.visible=gap<6&&normal.y>.75;
    if(r.cast.visible){
        // Project the late-afternoon shadow along the driving surface.
        vec.set(-.52,0,.838).multiplyScalar(1+gap*.7);
        vec.addScaledVector(normal,-vec.dot(normal)-.008);
        r.cast.position.copy(r.base.position).add(vec);
        r.cast.material.opacity=.38*(1-gap/6);
    }
}
function carriedOnBank(c,y){
    return c.grounded&&c.surfaceNormal?.y<.999&&Math.abs((c.surfaceY||0)-y)>.0003;
}
export function updateCar(group,car,dt,time){
    const r=group.userData.rig;
    if(!r) return;
    const a=car.a||0, speed=car.speed||0, kit=car.kit||{}, dead=car.hp<=0;
    r.wreckTime=dead?(r.wreckTime||0)+dt:0;
    if(r.wreckTime>=6){ group.visible=false; return; }
    group.visible=true;
    const y=car.y||0,grounded=car.grounded!==false;
    group.position.set(car.x||0,y+1-Math.max(0,r.wreckTime-5.45)*4.88,car.z||0);
    if(car.q) r.pivot.quaternion.copy(car.q);
    else r.pivot.quaternion.setFromAxisAngle(up,-a);
    shadows(r,car,a,y);
    if(grounded&&!r.grounded) r.squash=clamp(-r.lastVy*.013,.025,.163);
    r.squash*=Math.exp(-dt*9);
    r.grounded=grounded; r.lastVy=car.vy||0;
    r.spinSpeed=grounded?speed:r.spinSpeed*Math.exp(-dt*.57);
    r.spin=(r.spin-r.spinSpeed*dt/.487)%TAU;
    for(let i=0;i<4;i++){
        const w=r.wheels[i];
        w.rotation.x=r.spin;
        if(i<2) w.rotation.y=-(car.turn||0)*.319;
    }
    r.frame.position.y=dead?-.19:grounded?Math.sin(time*24)*Math.min(.019,Math.abs(speed)*.0006)-r.squash:0;
    r.frame.rotation.z=dead?-.066:grounded?(car.turn||0)*Math.min(.067,Math.abs(speed)*.00152):0;
    r.frame.rotation.x=dead?.039:car.boosting&&grounded?.033:0;
    r.body.material=dead?burnt:car.hurt>.111?struck:coat;
    r.lamps.visible=r.tail.visible=r.turret.visible=!dead;
    r.tail.material=grounded&&(car.drifting||speed<r.lastSpeed-10*dt)?brake:running;
    r.lastSpeed=speed;
    r.jets.visible=!!car.boosting&&!dead;
    if(r.jets.visible) r.jets.scale.z=(grounded?1.33:1.55)+.18*Math.sin(109*time)+.16*Math.sin(71*time);
    const primary=kit.primary||0, barrels=car.stats?.barrels||1, gun=primary+':'+barrels;
    if(r.gun!==gun){
        r.gun=gun;
        r.turret.geometry.dispose();
        r.turret.geometry=cannon(primary,r.color,barrels);
        r.flare.position.z=primary===1?-1.126:primary===5?-1.42:-1.54;
    }
    // Transform world-space aim into the driver's rolling reference frame.
    // Only the turret tracks a target; the body always follows the physics.
    const yaw=car.aim??a,pitch=car.aimPitch||0;
    localInverse.copy(r.pivot.quaternion).multiply(r.frame.quaternion).invert();
    vec.set(Math.sin(yaw)*Math.cos(pitch),Math.sin(pitch),-Math.cos(yaw)*Math.cos(pitch)).applyQuaternion(localInverse);
    r.turret.rotation.set(Math.asin(clamp(vec.y,-1,1)),Math.atan2(-vec.x,-vec.z),0,'YXZ');
    r.flare.visible=car.flash>0;
    r.turret.position.y=1.938-(r.flare.visible?.026:0);
    const plates=kit.armor||[];
    let key=(car.boss?100:0)+(kit.secondary||0);
    for(let i=0;i<5;i++){
        const hp=kit.integrity?.[i];
        key=key*10+(!plates[i]||hp<=0?0:plates[i]+(hp<.4?3:0));
    }
    if(key!==r.plates){
        r.plates=key;
        if(r.attachments){ r.frame.remove(r.attachments); r.attachments.geometry.dispose(); }
        const parts=equipment(car);
        r.attachments=parts?add(r.frame,parts,coat):null;
    }
    if(r.attachments) r.attachments.visible=!dead;
}
export function disposeCar(group){
    const r=group?.userData?.rig;
    if(!r) return;
    group.removeFromParent();
    for(const mesh of [r.body,r.attachments,r.turret]) mesh?.geometry.dispose();
    r.base.material.dispose();r.cast.material.dispose();
    group.clear();
    delete group.userData.rig;
}

const collectColors={scrap:0xffc340,repair:0x4bf7a3,ammo:0xff7643,boost:0x4ceaff};
function token(type){
    const p = new Parts(), c=collectColors[type];
    p.oct(c,0,0,0,.974,.28,.974,PI/2);
    p.oct(0x15313b,0,0,0,.819,.35,.819,PI/2);
    if(type==='repair'){
        p.box(c,0,0,0,1.026,.291,.443); p.box(c,0,0,0,.291,1.026,.443);
    }else if(type==='boost'){
        for(const s of sides) for(const y of [-.169,.209]) p.box(c,s*.239,y,0,.694,.226,.452,0,0,-s*.59);
    }else if(type==='ammo'){
        for(const x of [-.304,0,.304]){
            p.box(c,x,-.062,0,.216,.541,.422);
            p.box(c,x,-.437,0,.239,.066,.434);
            p.box(c,x,.316,0,.219,.219,.431,0,0,PI/4);
        }
    }else{
        p.oct(c,0,0,0,.504,.443,.504,PI/2);
        p.oct(0x15313b,0,0,0,.243,.46,.243,PI/2);
    }
    return p.bake();
}
function missile(kind){
    const p=new Parts();
    if(kind===2){
        p.oct(0x413530,0,0,0,.161,1.166,.161,PI/2);
        p.oct(0xff391a,0,0,-.518,.159,.404,.159,PI/2);
        p.oct(0xffe196,0,0,.698,.223,.604,.223,PI/2);
        p.oct(0xff7129,0,0,1.233,.157,.643,.157,PI/2);
        for(let i=0;i<2;i++) p.box(0xc8b68c,0,0,.388,.648,.068,.273,0,0,i*PI/2);
    }else if(kind===3){
        p.oct(0x453d32,0,0,0,.353,.548,.353);
        p.oct(0xff9a22,0,0,0,.377,.202,.377);
        p.oct(0xff4216,0,.343,0,.142,.272,.142);
    }else{
        p.cyl(0xff3212,0,-.076,0,.819,.145,.819);
        p.cyl(0x232932,0,.014,0,.722,.229,.722);
        p.cyl(0xffb614,0,.136,0,.317,.107,.317);
        for(let i=0;i<6;i++) p.box(0xff6228,Math.sin(i*PI/3)*.53,.133,Math.cos(i*PI/3)*.53,.101,.053,.227,0,i*PI/3);
    }
    return p.bake();
}
const pickupGeo=Object.fromEntries(Object.keys(collectColors).map(k=>[k,token(k)]));
const projectileGeo={2:missile(2),3:missile(3),4:missile(4)};
const smokeGeo=new T.IcosahedronGeometry(1,0);
const chipGeo=new T.BoxGeometry(1,1,1);
const ringGeo=new T.RingGeometry(.958,1,60).rotateX(-PI/2);
const ringMat=new T.MeshBasicMaterial({transparent:true,opacity:.83,depthWrite:false,toneMapped:false,side:T.DoubleSide,forceSinglePass:true});
const smokeMat=new T.MeshBasicMaterial({transparent:true,opacity:.61,depthWrite:false});
const thrustMat=new T.MeshBasicMaterial({transparent:true,opacity:.77,blending:T.AdditiveBlending,depthWrite:false,toneMapped:false});
const bright=new T.MeshBasicMaterial({toneMapped:false});
const skidMat=new T.MeshBasicMaterial({color:0x111622,transparent:true,opacity:.43,depthWrite:false});
const dangerMat=new T.MeshBasicMaterial({color:0xff4921,transparent:true,opacity:.15,depthWrite:false});
const warningGeo=new T.CircleGeometry(1,56).rotateX(-PI/2);
const temp = new T.Object3D();
const random = Math.random;
const exhaustTint=new T.Color(),cool=new T.Color(0x385cff),hot=new T.Color(0x5dfcff);

function batch(group,geo,mat,cap){
    const mesh=new T.InstancedMesh(geo,mat,cap);
    mesh.instanceMatrix.setUsage(T.DynamicDrawUsage);
    mesh.frustumCulled=false;
    mesh.count=0;
    group.add(mesh);
    return mesh;
}
function put(mesh, color, x,y,z, sx=1, sy=1, sz=1, yaw=0, pitch=0, roll=0){
    if(mesh.count>=mesh.instanceMatrix.count) return;
    temp.position.set(x,y,z);
    temp.scale.set(sx,sy,sz);
    temp.rotation.set(pitch,yaw,roll,'YXZ');
    temp.updateMatrix();
    mesh.setMatrixAt(mesh.count,temp.matrix);
    if(color!=null) mesh.setColorAt(mesh.count,tint.set(color));
    mesh.count++;
}

// Time-sampled exhaust curves remain continuous through a dodge at 30 or
// 120 Hz. Sample in world coordinates so each pipe traces its own roll arc.
function stream(mesh,trail,p,boosting,time){
    const life=.148, period=1/75;
    if(!boosting){trail.active=false}
    else if(!trail.active || time-trail.last>.2 || p.distanceToSquared(trail.tip)>225){
        trail.samples.length=0;
        trail.active=true;
        trail.next=time+period;
        trail.samples.push({x:p.x,y:p.y,z:p.z,t:time});
    }else if(time>trail.last){
        const prev=trail.tip;
        while(trail.next<=time){
            const t=(trail.next-trail.last)/(time-trail.last);
            trail.samples.push({x:prev.x+(p.x-prev.x)*t, y:prev.y+(p.y-prev.y)*t, z:prev.z+(p.z-prev.z)*t,t:trail.next});
            trail.next+=period;
        }
    }
    trail.last=time;trail.tip.copy(p);
    const points=trail.samples;
    while(points.length&&points[0].t<time-life) points.shift();
    for(let i=0;i<points.length;i++){
        const a=points[i],b=points[i+1]||(boosting?p:null);
        if(!b) break;
        const dx=b.x-a.x,dy=b.y-a.y,dz=b.z-a.z,len=Math.hypot(dx,dy,dz);
        if(len<.01) continue;
        const h=1-(time-a.t)/life;
        const w=.25*h;
        exhaustTint.copy(cool).lerp(hot,h*h).multiplyScalar(h);
        put(mesh,exhaustTint,(a.x+b.x)/2,(a.y+b.y)/2,(a.z+b.z)/2,w,w,len+.043,
            Math.atan2(dx,dz),Math.atan2(-dy,Math.hypot(dx,dz)));
    }
}
function plume(){return {tip:new T.Vector3(),samples:[],active:false}}

// Pools are capped even during chain reactions. Every tracer, skid mark and
// debris chip is batched by material rather than drawing individual objects.
export class FX {
    constructor(scene){
        const g=this.group=new T.Group();
        scene.add(g);
        this.particles=[];
        this.tracers=[];
        this.waves=[];
        this.skidMarks=[];
        this.wrecks=new WeakMap();
        this.streams=new WeakMap();
        this.spawnAt=0;
        this.smoke=batch(g,smokeGeo,smokeMat,192);
        this.chips=batch(g,chipGeo,bright,336);
        this.lines=batch(g,chipGeo,bright,96);
        this.plumes=batch(g,chipGeo,thrustMat,224);
        this.rings=batch(g,ringGeo,ringMat,80);
        this.warning=batch(g,warningGeo,dangerMat,2);
        this.skids=batch(g,chipGeo,skidMat,132);
        this.icons={};
        for(const [k,geometry] of Object.entries(pickupGeo)) this.icons[k]=batch(g,geometry,glow,48);
        this.ammo={};
        for(const [k,geometry] of Object.entries(projectileGeo)) this.ammo[k]=batch(g,geometry,glow,48);
    }
    particle(x,y,z,color,size,speed,rise,life,smoke=false,dx=0,dz=0,dy=0){
        if(this.particles.length>=448) return;
        const angle=random()*TAU, v=speed*(.32+random()*.68);
        this.particles.push({x,y,z,color,size:size*(.67+random()*.58),life,age:0,smoke,
            vx:dx+Math.sin(angle)*v, vy:dy+rise*(.33+random()*.85), vz:dz+Math.cos(angle)*v,angle});
    }
    event(e){
        const {x,z}=e, y=e.y??1.22;
        if(e.type==='tracer'){
            if(this.tracers.length<96) this.tracers.push({x,y,z,tx:e.tx,ty:e.ty??1.107,tz:e.tz,c:e.color||0xffdf84,age:0});
        }else if(e.type==='blast'){
            if(this.waves.length<18) this.waves.push({x,y:Math.max(y,.164),z,r:e.radius||7,age:0});
            for(let i=0;i<20;i++){
                this.particle(x,y,z,i%3===0?0xfff2a1:0xff5d16,1.35,7,5,.39+random()*.28,true);
                this.particle(x,y,z,i%2===0?0xffb034:0xfff2bc,.22,18,14,.52+random()*.55);
                if(i%2===0) this.particle(x,y,z,i%4===0?0x443943:0x2f2d33,1.05,3.7,4.7,1.41+random()*.48,true);
            }
        }else if(e.type==='shockwave'){
            const height=y+.115;
            for(const scale of [1,.85]){
                if(this.waves.length<18)this.waves.push({x,y:height,z,r:e.radius*scale,age:0,color:scale===1?0x5dfaff:0xe7fdff});
            }
            for(let i=0;i<24;i++){
                const a=TAU*i/24,dx=Math.sin(a),dz=Math.cos(a);
                this.particle(x+dx,height,z+dz,i%2?0x62ebff:bone,.166,.6,3,.34,false,dx*21,dz*21);
            }
        }else if(e.type==='jump'||e.type==='flip'||e.type==='land'||e.type==='pad'){
            const landing=e.type==='land',pad=e.type==='pad',flip=e.type==='flip';
            const color=landing?0xffb854:pad?0xffeb87:flip?0x9f8cff:0x65efff;
            const speed=clamp(Math.abs(e.amount||0)/25,.35,1.6);
            if(this.waves.length<18) this.waves.push({x,y:Math.max(.095,y),z,r:landing?1.7+speed:flip?2.8:2.3,age:0,color});
            for(let i=0;i<(landing?13:8);i++){
                this.particle(x,y,z,i%3?color:bone,.153,9+speed*2,landing?2.6:4,.22+random()*.21);
                if(landing&&i%2) this.particle(x,y,z,0xac9888,.38*speed,7,1.5,.48,true);
            }
        }else if(e.type==='hit'||e.type==='crash'||e.type==='pickup'){
            const pickup=e.type==='pickup';
            const amount=pickup?15:e.type==='crash'||e.ram?13:5;
            for(let i=0;i<amount;i++){
                const color=pickup?collectColors[e.what]||bone:i%3===0?0xff8735:0xffdd80;
                this.particle(x,y,z,color,pickup?.201:.113,pickup?4:13,pickup?9:8,.29+random()*.24);
            }
        }
    }
    trails(cars,projectiles,time){
        for(const c of cars){
            const hp=c.hp / c.stats.hp;
            if(hp<.6){
                const dead=c.hp<=0;
                if(dead){
                    if(!this.wrecks.has(c)) this.wrecks.set(c,time);
                    if(time-this.wrecks.get(c)>5.4) continue;
                }
                const {x,y,z}=point(c,0,1.344,-1.374);
                this.particle(x,y,z,dead?0x262228:0x6f7071,dead?.69:.396,.84,2.47,dead?1.76:1.1,true);
                if(hp<.23) this.particle(x,y+.15,z,random()<.45?0xff9c12:0xfc4f1d,.36,.89,3.6,.45,true);
            }
            if(c.hp<=0) continue;
            for(const s of sides){
                if(c.boosting){
                    const {x,y,z}=point(c,.627*s,.495,3.37);
                    const tail=point(c,.627*s,.495,4.37);
                    this.particle(x,y,z,0x51d9fe,.201,.68,.39,.16,true,(tail.x-x)*8,(tail.z-z)*8,(tail.y-y)*8);
                }
                if(c.drifting&&c.grounded!==false&&Math.abs(c.speed)>5){
                    const {x,y,z}=point(c,1.07*s,.197,1.5);
                    this.particle(x,y,z,0xb9afa5,.331,1.14,.988,.734,true);
                    if((c.surfaceNormal?.y??1)>.997){
                        if(this.skidMarks.length>=132) this.skidMarks.shift();
                        this.skidMarks.push({x,z,y:(c.surfaceY||0)+.025,t:time,a:c.a,len:Math.min(3,.51+Math.abs(c.speed)*.054)});
                    }
                }
            }
        }
        for(const p of projectiles){
            if(p.kind===2) this.particle(p.x,p.y,p.z,0xd7c19a,.316,.771,.89,.51,true);
            if(p.kind===3) this.particle(p.x,p.y,p.z,0xffbf52,.154,.688,.678,.318);
        }
    }
    update(battle,dt){
        const {cars,projectiles,pickups,time}=battle;
        for(const b of this.group.children) b.count=0;
        if(time>=this.spawnAt&&dt>0){
            this.trails(cars,projectiles,time);
            this.spawnAt=Math.max(this.spawnAt+.05,time+.002);
        }
        for(const c of cars){
            let pair=this.streams.get(c);
            if(!pair){pair=[plume(),plume()];this.streams.set(c,pair)}
            for(let i=0;i<2;i++){
                const p=point(c,sides[i]*.627,.495,2.52);
                stream(this.plumes,pair[i],p,c.boosting&&c.hp>0,time);
            }
        }
        for(const p of pickups){
            const a=time*1.8+p.x*.07+p.z*.129;
            const c=collectColors[p.type]||bone;
            put(this.icons[p.type]||this.icons.scrap,null,p.x,(p.y||0)+1.34+Math.sin(a*1.28)*.148,p.z,1,1,1,a*.62);
            put(this.rings,c,p.x,(p.y||0)+.046,p.z,1.25,1,1.25);
        }
        for(const p of projectiles){
            const rot=p.kind===3?time*7:0;
            put(this.ammo[p.kind],null,p.x,p.y,p.z,1,1,1,-p.a,p.pitch??rot,rot);
            if(p.kind===4){
                const r=1.44+.28*Math.sin(time*12);
                put(this.rings,0xff3025,p.x,Math.max(.055,p.y-.172),p.z,r,1,r);
            }
        }
        for(const c of cars) if(c.boss&&c.hp>0&&c.pulse<1.8){
            const r=c.radius, warning=c.pulse<.6;
            const height=c.y||0;
            put(this.rings,warning?0xffedaa:0xff4b24,c.x,height+.089,c.z,r,1,r);
            const progress=.02+(1-c.pulse/1.8)*.978;
            put(this.rings,0xff3a18,c.x,height+.079,c.z,r*progress,1,r*progress);
            put(this.warning,null,c.x,height+.062,c.z,r,1,r);
        }
        for(let i=this.waves.length-1;i>=0;i--){
            const p=this.waves[i], t=p.age/.365;
            if(t>=1){ this.waves.splice(i,1);continue; }
            const r=.2+p.r*(2*t-t*t);
            put(this.rings,p.color||(t>.7?0xff6736:0xffd583),p.x,p.y,p.z,r,1,r);
            p.age+=dt;
        }
        for(let i=this.tracers.length-1;i>=0;i--){
            const p=this.tracers[i], t=p.age/.076;
            if(t>=1){ this.tracers.splice(i,1); continue; }
            const dx=p.tx-p.x, dz=p.tz-p.z, dy=p.ty-p.y;
            const length=Math.hypot(dx,dz,dy), start=t*.922;
            const center=(start+1)*.5, width=.079*(1-t*.711);
            put(this.lines,p.c,p.x+center*dx,p.y+center*dy,p.z+center*dz,width,width,length*(1-start),
                Math.atan2(dx,dz),Math.atan2(-dy,Math.hypot(dx,dz)));
            p.age+=dt;
        }
        while(this.skidMarks.length&&time-this.skidMarks[0].t>5.7) this.skidMarks.shift();
        for(const p of this.skidMarks) put(this.skids,null,p.x,p.y,p.z,.313,.008,p.len,-p.a);
        for(let i=this.particles.length-1;i>=0;i--){
            const p=this.particles[i], t=p.age/p.life;
            if(t>=1){
                this.particles[i]=this.particles[this.particles.length-1];
                this.particles.pop();
                continue;
            }
            p.x+=p.vx*dt;p.y+=p.vy*dt;p.z+=p.vz*dt;
            if(!p.smoke) p.vy-=dt*20;
            if(p.y<.102){ p.y=.102; p.vy=Math.abs(p.vy)*.34; }
            const size=p.size*(p.smoke?Math.min(.51+1.4*t,2.6*(1-t)):1-t);
            put(p.smoke?this.smoke:this.chips,p.color,p.x,p.y,p.z,size,size,p.smoke?size:size*2.3,p.angle+p.age*4,p.age*8);
            p.age+=dt;
        }
        for(const b of this.group.children){
            b.visible=b.count>0;
            if(!b.visible) continue;
            b.instanceMatrix.needsUpdate=true;
            if(b.instanceColor) b.instanceColor.needsUpdate=true;
        }
    }
    dispose(){
        this.group.removeFromParent();
        for(const b of this.group.children) b.dispose();
        this.group.clear();
        this.skidMarks.length=this.waves.length=this.particles.length=this.tracers.length=0;
    }
}
