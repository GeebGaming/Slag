import {build} from 'esbuild';
import fs from 'node:fs';
import {fileURLToPath} from 'node:url';
process.chdir(fileURLToPath(new URL('.',import.meta.url)));
const dev=process.argv.includes('--test');
const bundled=await build({entryPoints:['src/main.js'],bundle:true,write:false,minify:!dev,
    target:'es2020',legalComments:'none',define:{'__QA__':String(dev)}});
const read=f=>fs.readFileSync(f,'utf8');
let css=read('src/style.css');
for(const [font,weight] of [['anton',400],['barlow',600],['barlow',800],['ibm-plex-mono',600]]){
 const data=fs.readFileSync('node_modules/@fontsource/'+font+'/files/'+font+'-latin-'+weight+'-normal.woff2');
 css='@font-face{font-family:'+font+';font-weight:'+weight+';font-display:swap;src:url(data:font/woff2;base64,'+data.toString('base64')+') format("woff2")}'+css;
}
const notices=['three','@fontsource/anton','@fontsource/barlow','@fontsource/ibm-plex-mono'].map(n=>n+'\n'+read('node_modules/'+n+'/LICENSE')).join('\n\n');
const html=read('src/template.html').replace('/*STYLE*/',()=>css)
 .replace('/*GAME*/',()=>bundled.outputFiles[0].text.replace(/<\/script/gi,'<\\/script'))
 .replace('<!--NOTICES-->',()=>'<'+ '!--\n'+notices.replaceAll('--','- -')+'\n-->');
fs.mkdirSync('dist',{recursive:true});
fs.writeFileSync(dev?'qa.html':'dist/index.html',html);
if(!dev)fs.writeFileSync('dist/Notices.txt',notices);
console.log('Built',dev?'QA':'release',Buffer.byteLength(html),'bytes');
