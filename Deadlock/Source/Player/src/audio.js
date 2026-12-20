import {clips} from './sounds.js';

let ac,profile,engine,music,slide=0;
const buffer={},voices=[];
export async function wake(up){
    profile=up;
    try {
        if(ac){if(ac.state==='suspended')ac.resume();return}
        ac=new AudioContext();
        await ac.resume();
        await Promise.all(Object.entries(clips).map(async ([key,v])=>{
            buffer[key]=await ac.decodeAudioData(Uint8Array.from(atob(v),s=>s.charCodeAt(0)).buffer);
        }));
        music=play('Pulse',0,true);
        engine=play('Motor',0,true);
    } catch(e){ console.warn('Audio unavailable', e.message) }
}
function play(id, gain, loop=false){
    if(!ac||!buffer[id])return;
    const src=ac.createBufferSource(), vol=ac.createGain();
    src.buffer=buffer[id];src.loop=loop;vol.gain.value=gain;
    src.connect(vol);vol.connect(ac.destination);
    if(!loop){
        if(voices.length>=18)voices.shift().stop();
        voices.push(src);
        src.onended=()=>{const i=voices.indexOf(src);if(i>=0)voices.splice(i,1);vol.disconnect();src.disconnect()};
    }
    src.start();
    return {src,vol};
}
export function sound(name,gain=.65){
    if(profile&&!profile.muted)play(name,gain*profile.master*profile.effects);
}
export function mix(car,active){
    if(!engine||!music)return;
    const master=profile.muted||document.hidden?0:profile.master;
    const moved=active&&car?.hp>0;
    const rate=Math.min(2.3,.62+Math.abs(car?.speed||0)*.034);
    engine.src.playbackRate.setTargetAtTime(rate,ac.currentTime,.08);
    engine.vol.gain.setTargetAtTime(moved?master*profile.effects*.31:0,ac.currentTime,.04);
    music.vol.gain.setTargetAtTime(master*profile.music*(active?.5:.28),ac.currentTime,.08);
    if(moved&&car.drifting&&Math.abs(car.speed)>8&&ac.currentTime>slide){
        slide=ac.currentTime+.36;sound('Slide',.2);
    }
}
