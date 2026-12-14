// Regenerate the game's original vector art with Node and @resvg/resvg-js.
const { Resvg } = require('@resvg/resvg-js');
const fs = require('fs');
const out = __dirname+'/../BigFatFish/Assets/Resources/Harbor/';
fs.mkdirSync(out,{recursive:true});
const repeat=(n,fn)=>Array.from({length:n},(_,i)=>fn(i)).join('');
const grad=(id,...colors)=>'<linearGradient id="'+id+'" x2="0" y2="1">'+colors.map((c,i)=>'<stop offset="'+i/(colors.length-1)+'" stop-color="#'+c+'"/>').join('')+'</linearGradient>';
const dot=(x,y,r,c)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="#${c}" stroke="none"/>`;
const star=(x,y,r,c='fff')=>`<path transform="translate(${x} ${y}) scale(${r/10})" fill="#${c}" stroke="none" d="M0 -10Q1 -1 8 0Q1 1 0 10Q-1 1 -8 0Q-1 -1 0 -10"/>`;
function draw(name,body,size=100,width=192){
 const svg=`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${size} ${size}" width="${width}" height="${width}" stroke-linecap="round" stroke-linejoin="round">${body}</svg>`;
 fs.writeFileSync(out+name+'.png',new Resvg(svg).render().asPng());
}
function icon(name,top,base,stroke,body){
 draw(name,grad('paint',top,base)+`<g stroke="#${stroke}" stroke-width="4.5" fill="url(#paint)">${body}</g>`);
}
icon('Feed','ffe391','ff9944','964d41',`
 <ellipse cx="50" cy="70" rx="45" ry="18" fill="#8ecde4"/><ellipse cx="50" cy="64" rx="45" ry="17" fill="#fffdfa"/>
 <g transform="rotate(-13 50 46)"><path d="M68 37Q99 8 90 45Q99 81 67 54" fill="#f68e3c"/>
 <path d="M8 48C8 15 53 11 70 35Q79 45 70 56C50 82 8 78 8 48Z"/>
 <path d="M19 36Q27 25 41 27" stroke="#fff6c8" fill="none"/>
 <path d="M46 36q8 9 0 18M57 37q7 8 0 16" fill="none" stroke="#d97834" stroke-width="4"/>
 ${dot(29,43,5,'603345')+dot(30,41,1.8,'fff')+dot(24,53,4,'ff8561')}</g>${star(79,16,12,'fff1a3')}`);
icon('Pudding','fff3ab','ffad3c','9c5247',`
 <ellipse cx="50" cy="74" rx="45" ry="16" fill="#fff"/>
 <path d="M17 68L24 34H76L83 68C82 84 18 84 17 68Z"/>
 <path d="M23 40C18 20 82 20 77 40Q75 48 64 46Q60 63 51 47Q22 47 23 40" fill="#da7044"/>
 <path d="M36 28Q32 19 44 18Q54 3 61 20Q74 29 60 32T36 28" fill="#fff9e8"/>
 ${dot(59,16,11,'f74b64')+dot(56,12,3,'fff')}`);
icon('Chat','a1f4ff','4baff3','375490',`
 <path d="M43 67Q28 34 64 34C96 34 102 62 87 75L89 89L73 82Q49 85 43 67" fill="#b3b6ff"/>
 <path d="M14 62C-8 30 19 10 43 10C90 10 96 75 39 73L14 84Z"/>
 <path d="M18 34Q22 24 34 23" stroke="#fff" fill="none"/>
 ${[26,42,58].map(x=>dot(x,45,4.6,'31508a')).join('')}`);
icon('Games','e4dfff','9b83f2','4d428b',`
 <path d="M36 23Q36 12 47 12H55Q65 12 65 23" fill="#ffaf93"/>
 <path d="M14 38C18 19 28 19 50 23C72 19 82 19 86 38C108 98 83 96 66 70H34C17 96 -8 98 14 38Z"/>
 <path d="M18 37Q22 24 36 28M68 28Q80 26 82 37" fill="none" stroke="#fff"/>
 <path d="M21 49H39M30 40V58" stroke-width="8"/>
 <circle cx="66" cy="53" r="6" fill="#fff49c" stroke-width="3"/><circle cx="78" cy="42" r="6" fill="#ff929b" stroke-width="3"/>`);
icon('Diary','ffced4','f48498','894563',`
 <g transform="rotate(-10 50 50)"><rect x="17" y="14" width="66" height="78" rx="9" fill="#fff1ce"/>
 <path d="M23 82H75" stroke="#e2b39b" stroke-width="3"/>
 <path d="M17 82V17Q17 7 28 7H76Q83 7 83 14V73H27Q17 73 17 82Z"/>
 <path d="M30 10V70" stroke="#c26278" stroke-width="3"/>
 <path d="M57 58C25 37 46 21 57 34C69 21 90 36 57 58" stroke-width="3" fill="#fff7dc"/>
 <path d="M55 76V96L64 90L73 96V76" fill="#ffe082" stroke-width="3"/></g>`);
icon('Settings','baf6eb','65babf','30597b',`
 <path d="M${repeat(8,i=>[[-10,-33],[-8,-44],[8,-44],[10,-33]].map(([x,y])=>{let a=i*Math.PI/4;return (50+x*Math.cos(a)-y*Math.sin(a))+','+(50+x*Math.sin(a)+y*Math.cos(a))+' '}).join(''))}Z"/>
 <circle cx="50" cy="50" r="23" fill="#ebffff" stroke="none"/><circle cx="50" cy="50" r="16" fill="#fffaf0"/>`);
icon('Key','fff39c','ffad3e','945225',`<path d="M47 62L22 87H7V72L36 43A28 28 0 1 1 47 62Z" stroke-width="7"/>${dot(68,31,10,'fff')}`);
icon('Log','b5e8ff','6f99fa','40528b',`<rect x="18" y="12" width="67" height="78" rx="10"/><rect x="30" y="22" width="46" height="55" rx="4" fill="#fff" stroke="none"/><path d="M40 37H65M40 49H65M40 61H56M10 31H23M10 49H23M10 67H23"/>`);
// A circular picture window with a tide pool, distant headland and sailboat.
let seed=7;
function rand(){seed=seed*16807%2147483647;return seed/2147483647}
function sea(night){
 const sky=night?['182153','4c60af','d996cb']:['449af2','79dfff','fffcdd'];
 const water=night?['845ba8','3458ac','182e76']:['3896d2','31c1db','8aecd7'];
 const cloud=(x,y,s)=>`<g transform="translate(${x} ${y}) scale(${s})"><path fill="#${night?'8480be':'fefbff'}" d="M-101 0Q-90 -15 -57 -16Q-45 -51 -10 -40C-2 -99 75 -84 76 -34Q123 -43 135 -14Q160 -12 168 0Z"/><path fill="#${night?'6264ae':'d8f3ff'}" d="M-55 0Q-44 -29 1 -20Q40 -54 63 -21Q81 -24 110 0"/></g>`;
 const moon=night?`<path fill="#ffeda0" d="M360 86A53 53 0 1 0 414 155Q337 180 360 86"/>`:`${dot(361,147,64,'fff1ae')}${dot(361,147,53,'fffbcc')}`;
 return grad('sky',...sky)+grad('sea',...water)+`
 <rect width="512" height="300" fill="url(#sky)"/>
 ${moon}${night?repeat(49,()=>star(rand()*512,rand()*240,rand()*7+2)):''}
 ${cloud(32,221,1.15)}${cloud(158,239,.54)}${cloud(455,211,.74)}
 <path d="M0 228Q93 235 168 277Q213 243 290 277Q351 250 423 264L512 221V310H0" fill="#${night?'6253a1':'8acedf'}"/>
 <rect y="281" width="512" height="231" fill="url(#sea)"/>
 <path d="M0 264L63 246L131 254L200 308H0" fill="#${night?'322d63':'518ca4'}"/>
 <path d="M0 265Q68 202 145 254L179 283Q125 261 100 274L75 264L0 289" fill="#${night?'54497f':'7cc898'}"/>
 <g transform="translate(120 245)" stroke-width="4" stroke="#${night?'302461':'507098'}">
 <path d="M-23 0L-13 -96H13L23 0Z" fill="#fff7e7"/><path d="M-18 -40H18L16 -62H-16Z" fill="#fa7770" stroke="none"/>
 <rect x="-14" y="-119" width="28" height="23" fill="#ffdf6c"/>
 <path d="M-22 -119L0 -138L22 -119ZM-24 -95H24" fill="#fb6866"/></g>
 ${repeat(72,()=>{let y=287+rand()*200;return `<rect x="${rand()*500}" y="${y}" width="${8+rand()*53}" height="${2+rand()*6}" fill="white" opacity="${rand()*.54+.1}" rx="5"/>`})}
 ${repeat(18,()=>`<ellipse cx="${357+rand()*84-41}" cy="${289+rand()*143}" rx="${rand()*49+13}" ry="4" fill="#fff6ba" opacity=".72"/>`)}
 <g transform="translate(258 359)"><path fill="#5c457b" d="M-51 -4H48L33 13H-34Z"/><path fill="#fff5dc" d="M0 -104V-11H-49Z"/><path fill="#ff8977" d="M6 -78V-11H42Z"/><path fill="#ffce6a" d="M5 -89V-111L31 -97Z"/></g>
 ${repeat(12,()=>star(48+rand()*416,293+rand()*131,rand()*10+6))}
 ${night?'':'<path d="M187 135q9 -8 20 4q5 -15 20 -16 M231 167q9 -7 18 3q7 -12 15 -10" stroke="#4a7cb0" stroke-width="6" fill="none"/>'}
 <path d="M29 301L224 0H286L61 354ZM98 352L313 0H334L114 362Z" fill="white" opacity=".13"/>
 <circle cx="256" cy="256" r="248" fill="none" stroke="#244678" opacity=".24" stroke-width="16"/> `;
}
draw('Coast',sea(false),512,512);
draw('Moonlight',sea(true),512,512);
const ring=(r,c,w,d='')=>`<circle cx="500" cy="500" r="${r}" fill="none" stroke="#${c}" stroke-width="${w}" stroke-dasharray="${d||'none'}"/>`;
const rays=(n,fn)=>repeat(n,i=>`<g transform="rotate(${i*360/n} 500 500)">${fn(i)}</g>`);
draw('Tide',grad('a','6eb8e2','94e1e3')+`
 <rect width="1000" height="1000" fill="url(#a)"/>
 ${ring(467,'526cba',68)}${ring(446,'669bda',72)}${ring(482,'ffebb6',9)}${ring(471,'fff4d8',3,'9 6')}
 ${ring(410,'a4e7f3',15)}${ring(393,'e0fbf3',6)}${ring(372,'daffff',3,'12 8')}
 ${rays(40,i=>i%2?dot(500,56,8,'c6f3f7'):star(500,56,23,'fff0b4'))}
 ${rays(20,i=>`<path d="M441 118Q500 206 559 118" fill="none" stroke="#d9fffc" stroke-width="6"/>${dot(500,139,5,'fffde3')}`)}
 <g opacity=".65">${rays(8,i=>`<path d="M500 199Q516 393 559 441L500 500L441 441Q487 393 500 199" fill="#a6ecee"/>${star(500,187,16,'fff6d9')}${star(567,245,11,'fff')}${dot(604,226,6,'fff')}`)}</g>
 ${ring(241,'acedef',4)}${ring(236,'bcf3fa',2)}
 `,1000,1024);
draw('Duvet',grad('fabric','bcbaf7','979ae9','7178c8')+`
 <rect width="768" height="768" fill="url(#fabric)"/>
 ${repeat(8,j=>repeat(6,i=>{const x=i*143+(j%2)*71,y=j*89+6;return `<path d="M${x} ${y}l71 -89l71 89l-71 89Z" stroke="#ede7ff" stroke-opacity=".23" stroke-width="2" stroke-dasharray="6 4" fill="none"/>${(i+j)%3==0?`<path transform="translate(${x} ${y}) rotate(-22)" fill="#fff1b6" d="M0 -22A22 22 0 1 0 22 7Q-12 16 0 -22"/>`:star(x,y,16,'fff4ef')}${dot(x+26,y-17,4,'fff8df')}`}))}
 ${repeat(13,i=>dot(i*64,730,32,'dbd8ff'))}
 <path d="M0 717H768" stroke="#fff4d9" stroke-width="5"/><path d="M0 701H768" stroke="#fff4d9" stroke-width="3" stroke-dasharray="9 6"/>
 <path d="M121 0V768" stroke="#4b479b" opacity=".28" stroke-width="36"/>
 <path d="M56 0V768" stroke="#e6deff" stroke-width="114"/><path d="M88 0V768" stroke="#afabe4" stroke-width="5"/>
 <path d="M78 0V768" stroke="#fff" stroke-width="4" stroke-dasharray="12 8"/>
 `,768,512);
function glow(id,c,alpha){return `<radialGradient id="${id}"><stop stop-color="#${c}" stop-opacity="${alpha}"/><stop offset="1" stop-color="#${c}" stop-opacity="0"/></radialGradient>`}
draw('Wallpaper',grad('base','efbaa9','ffe1cd','fff0d6','edbfae')+glow('sun','fffceb',.9)+glow('shadow','8e5870',.54)+`
 <rect width="3300" height="3300" fill="url(#base)"/>
 ${repeat(23,i=>`<rect x="${i*150}" y="0" width="26" height="3300" fill="#f2a697" opacity=".21"/>
 <rect x="${i*150+9}" width="8" height="3300" fill="#fff7e4" opacity=".66"/>`)}
 ${repeat(12,i=>repeat(9,j=>{let x=86+i*300,y=488+j*300+(i%2)*150;return `<g transform="translate(${x} ${y})" opacity=".45">
 <path d="M-35 0Q-90 -50 -22 -48Q0 -95 23 -48Q90 -49 35 0L13 19H-13Z" fill="#fffcf2"/>
 <path d="M0 0V-49M-9 0L-31 -37M9 0L31 -37" stroke="#f1b19e" stroke-width="6" stroke-linecap="round"/>${star(-150,25,19)}${star(0,150,17)}${dot(0,48,6,'fff')}</g>`}))}
 <ellipse cx="1610" cy="2195" rx="1040" ry="1030" fill="url(#sun)"/>
 <ellipse cx="1590" cy="2253" rx="509" ry="510" fill="url(#shadow)"/>
 <ellipse cx="2490" cy="2320" rx="585" ry="127" fill="url(#shadow)"/>
 <ellipse cx="756" cy="2292" rx="410" ry="197" fill="url(#shadow)"/>
 <rect y="2731" width="3300" height="35" fill="#d28e75" opacity=".26"/>
 `,3300,1024);
draw('Display',grad('ocean','5255ae','669ee2','83e8ed')+`
 <rect width="512" height="512" fill="url(#ocean)"/>
 ${repeat(21,i=>i%2?star(rand()*512,rand()*446,rand()*16+8,'fffac6'):`<circle cx="${rand()*512}" cy="${rand()*512}" r="${rand()*18+9}" stroke="#bcffff" stroke-width="3" fill="none" opacity=".7"/>`)}
 ${repeat(3,i=>`<path d="M0 ${334+50*i}q75 -60 150 0t155 0t150 0t114 0V512H0Z" fill="#${['69bcdc','458dd0','456db9'][i]}"/>`)}
 <path d="M42 0H158L24 512H0V202ZM171 0H201L69 512H40" fill="#fff" opacity=".125"/>`,512,256);
for (const mood of ['Calm','Angry','Dream','Happy','Hungry']){
 const sleepy=mood==='Dream',frown=mood==='Hungry'||mood==='Angry';
 const line=(d)=>`<path d="${d}" fill="none" stroke-width="6"/>`;
 icon(mood,sleepy?'e6e6ff':frown?'ffdfad':'fff2a5',sleepy?'9cafe9':frown?'ff8d83':'ffc054','674665',`
 <circle cx="50" cy="50" r="43" stroke="none"/>
 <path d="M19 33Q27 18 44 16" stroke="#fff6df" fill="none"/>
 ${dot(25,58,8,'ff9d88')+dot(75,58,8,'ff9d88')}
 ${sleepy?line('M25 44q6 8 14 0M61 44q6 8 14 0'):mood==='Happy'?line('M25 48q6 -13 14 0M61 48q6 -13 14 0'):dot(32,45,5,'493753')+dot(68,45,5,'493753')}
 ${mood==='Angry'?line('M23 31L39 37M61 37L77 31'):''}
 ${sleepy?dot(50,64,7,'61485a'):frown?line('M40 67Q50 56 60 67'):line('M39 60Q51 74 61 60')}
 ${mood==='Happy'?star(83,22,14,'fff'):''}`);
}
