const fs = require('node:fs'), path=require('node:path'), sharp=require('sharp');
const output=(name)=>path.join(__dirname,'..','src',name);
const write=(name,data)=>fs.writeFileSync(path.join(__dirname,name),data);
const milk='#fff9e9', ivory='#fffdf2', cream='#f8f8ed', amber='#ffcd77', orange='#e67744', carmine='#ce543d', rust='#a14134', ink='#244957', sea='#5bb6c6', seaDark='#236f83', seaPale='#accfd1', teal='#247271', pine='#275956', kelp='#488681', olive='#8baf70', grass='#a6bd75', lime='#e2d67b';
let body='',seed=2, W=1600,H=400;
const random=()=>((seed=seed*16807%2147483647)/2147483647),
  r=(a,b)=>Math.round(a+(b-a)*random()),pick=a=>a[Math.floor(random()*a.length)],
  p=(c,d)=>body+=`<path fill="${c}" d="M${d}"/>`,
  l=(c,w,d)=>body+=`<path stroke="${c}" stroke-width="${w}" fill="none" stroke-linecap="round" stroke-linejoin="round" d="M${d}"/>`,
  rect=(c,x,y,w,h,q=0)=>body+=`<rect fill="${c}" x="${x}" y="${y}" width="${w}" height="${h}" rx="${q}"/>`,
  dot=(c,x,y,rx,ry=rx)=>body+=`<ellipse fill="${c}" cx="${x}" cy="${y}" rx="${rx}" ry="${ry}"/>`,
  group=(x,y,s=1,a=0,sy=s,opacity=1)=>body+=`<g transform="translate(${x} ${y}) rotate(${a}) scale(${s} ${sy})" opacity="${opacity}">`, end=()=>body+='</g>',
  grad=(name,cs,dir='x2="0" y2="1"')=>{body+=`<defs><linearGradient id="${name}" ${dir}>${cs.map((c,j)=>`<stop offset="${j/(cs.length-1)}" stop-color="${c}"/>`).join('')}</linearGradient></defs>`;return `url(#${name})`};
function reset(n){seed=547+n*421;body='';W=1600;H=400}
function svg(width,height){return `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${W} ${H}">${body}</svg>`}
function bird(x,y,size,rot=0,c=ink) {
  group(x,y,size,rot);p(c,'-34 -12Q-19 -17 -4 -4L0 0Q9 -14 27 -14L36 -12L22 -10Q14 -10 2 5L-1 5Q-14 -9 -20 -9Z');end()
}
function glint(x,y,a,c=milk) {
  group(x,y,a);p(c,'0 -14Q1 -1 10 0Q1 1 0 14Q-1 1 -10 0Q-1 -1 0 -14');end()
}
function cloud(x,y,s,c=ivory,a=.8) {
  group(x,y,s,0,s,a);
  p(c,'-181 0l32 -4q12 -10 27 -10q8 -14 38 -9q10 -18 26 -13q18 -21 42 -17q28 -37 67 3q23 -6 33 19q26 -6 33 12q37 1 40 12l34 6z');
  p(c,'-101 6h164l-105 4zM66 15h78l-28 4zM-193 2h36l-17 3z');
  end()
}
function water(y,a,b,colors,area=1600,density=1) {
  rect(grad('ocean',[a,b]),0,y,1600,410-y);
  for(let j=0;j<(400-y)*density;j++) {
    let d=random(),x=r(550,area),len=r(10,35)*(1+d*.72);
    group(x,Math.floor(y+(400-y)*d),1,random()*1.8-.9,0.4+d*.8,random()*.35+.65);
    p(pick(colors),`0 0l${Math.round(len*.43)} -1.7L${Math.round(len)} 0L5 1Z`);end()
  }
}
function sail(x,y,s,light=ivory,warm=milk,hull=ink) {
  group(x,y,s);l(hull,3,'-7 -3V-112');
  p(light,'-2 -108Q41 -66 46 -24L-2 -17Z');p(warm,'-14 -89L-51 -20L-14 -17Z');
  p(hull,'-63 -15Q-20 -6 59 -14L49 -1L-40 1Z');p('#d65a39','-9 -112L-9 -94L-39 -100Z');
  p(light,'-80 1H72L53 5H-48ZM-27 11H47L13 15Z');end()
}
function clump(x,y,s,cols=[pine,teal,olive,grass]){
  group(x,y,s);
  for(let j=0;j<19;j++){
    group(r(-14,14),r(-13,10),random()*.72+.5,r(-71,71));
    p(cols[j<7?0:r(1,3)],'0 7Q-13 -18 -3 -46Q12 -22 0 7Z');end()
  }
  end()
}
function bough(x,y,s,cols=[pine,teal,kelp,olive],a=-11){
  group(x,y,s,a);
  for(let j=0;j<7;j++) {
    let scale=1-j*.063;
    group(-j,-j*16,scale,-55+j*3);
    p(pick(cols),'0 0Q-20 -26 0 -46Q19 -20 0 0');end();
    group(-j,-j*16-4,scale,64-5*j);p(pick(cols),'0 0Q-15 -18 0 -40Q19 -22 0 0');end()
  }
  l(cols[0],2,'0 4L-6 -116');end()
}
function rough(d,a,x=0,y=0) {
  let result=[],n;
  function cut(start,end){if(Math.abs(end[0]-start[0])<8){result.push(end);return}
    let mid=[(start[0]+end[0])/2,(start[1]+end[1])/2+r(-4,5)*Math.min(1,(end[0]-start[0])/20)*a];cut(start,mid);cut(mid,end)}
  d.forEach((point,j)=>{if(j)cut(d[j-1],point);else result.push(point)});
  return result.map(([X,Y])=>`${(X+x).toFixed(1)} ${(Y+y).toFixed(1)}`).join('L')
}
function ridge(c,d,a=.66,y=440){p(c,rough(d,a)+`L${d.at(-1)[0]} ${y}H${d[0][0]}Z`)}
function tree(x,y,h,c,sh=c){
  group(x,y,h/125);
  rect(c,-2,-100,4,114);
  for(let j=0;j<9;j++){
    let b=j*2.2+4, t=-126+j*12+r(-2,2);
    p(c,`-1 ${t}Q-${b*.5} ${t+18} -${b} ${t+24}L-7 ${t+22}L-${b+4} ${t+28}L2 ${t+24}Z`);
    p(sh,`-1 ${t-1}Q${b*.5} ${t+18} ${b} ${t+21}L6 ${t+19}L${b+5} ${t+27}L-1 ${t+23}Z`)
  }
  end()
}
function blossom(x,y,s,col=[ivory,amber]){
  group(x,y,s,r(0,80));
  for(let k=0;k<5;k++){group(0,0,1,k*72);dot(col[0],0,-4.4,2.8,4);end()}dot(col[1],0,0,2.4);end()
}
function forest(c,d,h,q=12,base=null) {
  let edge=rough(d,.49).split('L').map(v=>v.split(' ').map(Number));p(c,edge.map(v=>v.join(' ')).join('L')+(base||`L${d.at(-1)[0]} 420H${d[0][0]}Z`));
  edge.forEach(([x,y],j)=>{if(j%q===0||random()<.53)tree(x,y+4,r(h*.4,h),c)})
}
function spray(x,y,rx,ry,n,colors){
  for(let j=0;j<n;j++) {let a=random()*Math.PI*2,b=random();dot(pick(colors),x+Math.cos(a)*b*rx,y+Math.sin(a)*b*ry,r(3,13),r(4,12))}
}

function love() {
  reset(5);
  const plum='#543749',berry='#bf425d',petal='#ffabaf',rose='#e56275',peach='#f8c5a5',shore='#74475e';
  rect(grad('dawn',['#cf89a3','#ffa794','#ffe6ac']),0,0,1600,240);
  dot('#ffc494',1006,181,110);dot('#fff1be',1006,181,96);
  cloud(696,98,1.2,'#ffead4',.48);cloud(824,149,.7,'#fff3cf',.65);
  cloud(1295,179,.9,'#ffdac1');cloud(1491,107,1.23,'#ffd4bf',.76);
  p('#ffebc0','778 181L910 172L962 176L1079 179L997 183ZM1168 141L1442 122L1450 138Z');
  ridge('#e39896',[[0,197],[618,146],[734,169],[790,195],[835,184],[883,191],[933,212],[1025,220],[1086,204],[1180,190],[1236,209],[1325,195],[1458,137],[1600,157]],.53);
  ridge('#b97584',[[0,212],[652,184],[747,192],[789,210],[809,204],[868,214],[926,226],[1052,228],[1239,207],[1288,210],[1361,188],[1394,193],[1494,144],[1600,137]],.39);
  ridge('#875a71',[[0,209],[712,170],[871,215],[889,222],[994,234],[1065,231],[1190,217],[1272,226],[1368,198],[1450,182],[1528,117],[1600,135]],.45);
  water(228,'#ffc298','#b66183',['#fdb88f','#ffd4b0','#ea8a91','#cf7990','#f79a9d','#fca6a5'],1598,1.33);
  for(let k=0;k<70;k++){let y=r(229,399),d=(y-229)/170;dot(pick([milk,'#ffdda5','#fff1aa']),1005+r(-82,80)*(1-d*.49),y,r(4,48)*(1-d*.5),r(7,17)/10)}
  for(const a of [[960,262,.8],[986,308,1.1],[1028,251,.46],[948,347,.61],[846,294,.54]])glint(...a);
  bird(942,109,.54,-7,shore);bird(979,89,.32,5,shore);bird(861,79,.33,-11,shore);
  p('#a16076','544 232L773 203L861 228L892 235L802 236L857 242H589ZM1276 249L1357 225L1421 225L1493 174L1600 152V255Z');
  // An old fruit tree leans over the shore.
  p(plum,'1592 -14L1542 114Q1502 144 1498 259L1459 252Q1489 156 1444 120Q1413 98 1363 90Q1429 91 1477 130Q1516 89 1465 69Q1421 46 1364 49Q1449 29 1507 67L1548 -14Z');
  for(let [x,y,s] of [[1362,-20,73],[1430,20,82],[1494,4,96],[1366,74,45],[1535,79,70],[1604,30,95]]) {
    dot('#a9546a',x,y,s,s*.62);spray(x,y,s*1.17,s*.76,74,['#b14c6b','#ce5e7b','#d96988','#e68196']);
    spray(x-13,y-19,s,.5*s,35,[rose,petal,'#ffc3bb']);
    for(let k=0;k<21;k++)blossom(x+r(-s,s),y+r(-s*.54,s*.46),r(3,11)/10,[pick([petal,'#ffcaba','#fa9e9d']),'#d45c6c']);
  }
  for(let k=0;k<94;k++){
    group(r(743,1577),r(39,394),r(6,17)/10,r(-65,48));
    p(pick([petal,'#e77e8d','#fdc8bc',ivory]),'-5 1Q-1 -4 6 -2Q3 3 -5 1');end()
  }
  // Timber landing
  p('#b96765','1038 339L1290 338L1468 407L850 410Z');
  p('#f9b185','1042 339L1288 338L1456 406H866Z');
  for(let x of [1086,1134,1181,1229])l('#b26767',1.3,`${x} 340L${x+(x-1157)*1.1} 407`);
  for(let y of [343,350,361,379,403]){let x=(y-339)*2.52;l('#c8786d',1.6,`${1038-x} ${y}H${1288+x}`)}
  p('#a85d66','1109 350L1165 349L1221 380L1187 371L1200 383L1167 377ZM1202 348H1243L1387 399L1316 406L1247 374Z');
  // He
  const hair='#4a3342',jacket='#4d455e',edge='#795465',trouser='#3b3247';
  group(1122,349);
  p(trouser,'-29 -143L32 -146L26 -70L25 -7L9 -7L-1 -70L-2 -102L-10 -69L-15 -5H-31L-33 -75Z');
  p('#685368','-28 -137L-25 -92L-31 -18L-34 -18L-34 -77ZM3 -95L7 -71L12 -14L8 -10L1 -65Z');
  p(hair,'-32 -12L-14 -12L-14 1H-44L-43 -5ZM9 -12H25L32 -5V1H9Z');
  p('#d48365','-49 -135L-36 -133L-38 -115Q-43 -108 -48 -113L-50 -118ZM37 -133L48 -134L54 -118Q62 -113 56 -107L49 -108L43 -115Z');
  p('#b87364','-11 -219L-9 -247L13 -250L17 -225L28 -223L15 -201L-15 -206Z');
  p(peach,'-13 -250Q-20 -275 6 -279Q32 -273 24 -250L20 -240L4 -232L-7 -240Z');
  p(hair,'-16 -249Q-19 -249 -20 -262Q-15 -260 -18 -269Q-13 -264 -7 -274L-12 -273Q4 -285 14 -278Q23 -279 30 -265L26 -267L25 -256L18 -259L15 -250L16 -244L10 -239L3 -240L-1 -236L-9 -240Z');
  p(milk,'-11 -228L16 -233L25 -217H-21Z');
  p(jacket,'-13 -225L16 -228L36 -216Q42 -209 42 -179L50 -128L35 -124L27 -168L34 -134L-33 -131L-30 -171L-36 -132L-52 -132L-44 -193Q-44 -215 -32 -218Z');
  p('#302f43','30 -208L27 -168L35 -133L16 -131L24 -180ZM-29 -186L-26 -145L-35 -133L-30 -171L-39 -149Z');
  p('#e48876','-10 -226L-35 -212L-42 -178L-48 -133L-53 -133L-44 -200L-38 -215Z');
  p(edge,'8 -222L31 -215L37 -203L19 -209ZM-24 -139L-7 -178L-12 -143Z');
  l('#40384f',1,'1 -223L0 -141');end();
  // She
  group(1222,349);
  p(peach,'-23 -78L15 -78L12 -7L2 -6L-5 -69L-12 -6L-23 -6Z');
  p('#743a50','-25 -10H-12L-11 1H-34L-34 -5ZM2 -9H12L23 -4V1H2Z');
  p('#eeaa89','-19 -211Q-29 -239 -3 -245Q20 -241 15 -215L8 -206L10 -192L-12 -187L-11 -204Z');
  
  p('#e68e70','-39 -157L-29 -157L-42 -122L-51 -109L-59 -111L-53 -122ZM23 -165H31L45 -124L50 -117L45 -110L37 -115Z');
  p('#f57d75','-5 -193L21 -190L41 -152L28 -143L16 -155L17 -131L-18 -128L-22 -158L-31 -140L-47 -146L-30 -184Z');
  p(berry,'22 -186L35 -168L43 -150L28 -143L19 -155L16 -134H-13L-20 -142L4 -144Z');
  p('#ea5b69','-21 -136L18 -137Q36 -91 67 -87Q51 -65 20 -63Q-19 -65 -50 -60L-42 -79Q-30 -101 -21 -136Z');
  p('#ad405b','10 -131Q39 -89 69 -88Q50 -71 36 -71Q9 -86 10 -131ZM-4 -130Q-2 -79 17 -63L-8 -65Q-14 -91 -4 -130Z');
  p('#ffc3a3','-21 -134L-13 -134L-38 -69L-48 -66ZM-29 -182L-40 -147L-47 -146Z');
  p('#823b53','-20 -139H19L21 -132H-21Z');
  p('#603745','-24 -220Q-26 -247 1 -247Q24 -245 22 -216Q21 -190 50 -176Q18 -173 5 -196Q10 -180 33 -171Q6 -158 -20 -174Q-29 -191 -24 -220Z');
  p('#442e40','3 -246Q27 -239 21 -203Q24 -183 55 -171Q24 -168 12 -192Q14 -170 38 -169Q8 -151 -18 -172Q15 -154 4 -189Z');
  l('#a55657',2,'-18 -230Q-28 -191 -7 -173');end();
  p('#c6735d','1161 234L1168 228L1174 231L1176 236Q1173 246 1167 243L1161 238Z');p('#f2b388','1161 234L1169 228L1174 231L1173 235L1168 233L1163 238Z');
  // Balloon cord and heart.
  l('#a1405b',1.6,'1266 233Q1323 206 1298 152Q1281 120 1280 108');
  group(1288,67,.97,11);
  p('#ad3256','0 -22C-24 -53 -65 -17 -25 14L0 37L28 12C64 -22 22 -50 0 -22Z');
  p('#e74460','0 -22C-25 -53 -64 -20 -26 12L-1 32L22 8C55 -25 20 -44 0 -22Z');
  p('#ff9e9f','-31 -6Q-40 -25 -20 -27Q-16 -26 -17 -23Q-26 -20 -26 -9Z');
  p('#b62e51','0 34L-5 44H6Z');end();
  // Field flowers
  p('#713e57','560 325L856 353L947 372L999 401H446ZM1259 403L1397 303L1570 206L1600 198V409Z');
  const shrub=[plum,'#75435d','#a4536b','#b86572'];
  for(let k=0;k<73;k++){
    let x=k<27?r(639,988):r(1309,1600),y=x<1000?411-(987-x)*.14:406-(x-1311)*.51;
    clump(x,y+r(-6,21),r(4,13)/10,shrub)
  }
  for(let k=0;k<72;k++){
    const x=k<28?r(706,998):r(1324,1593);
    blossom(x,r(x<1000?362:394-(x-1312)*.59,410),r(3,11)/10,pick([[ivory,orange],[petal,berry],[rose,milk]]))
  }
}

function birthday(){
  reset(6);
  const cherry='#d34642',syrup='#e6764c',cocoa='#a9543b',maroon='#a43639',frost='#fffcf1',vanilla='#ffedc8',peach='#f3c391',gold='#e79a2c';
  rect(grad('sky',['#f9c575','#ffe5a6','#fff4d6']),0,0,1600,402);
  dot('#ffebbf',1174,233,226);
  // Party bunting
  l(cocoa,2,'588 -54Q860 140 1109 -32Q1350 105 1616 -26');
  for(const [x,y,a,c] of [[696,11,17,teal],[750,24,9,cherry],[807,32,3,ivory],[862,32,0,sea],[915,28,-9,cherry],[973,15,-15,teal],[1025,-4,-21,ivory],[1255,25,11,cherry],[1311,34,4,teal],[1367,37,0,ivory],[1427,32,-8,cherry],[1477,27,-14,sea],[1535,11,-20,teal]]) {
    group(x,y,.97,a);p(c,'-22 0H22L0 57Z');l(milk,1.3,'-19 4H18');end()
  }
  function balloon(x,y,s,a,col,dark,light) {
    group(x,y,s,a);
    l('#b67045',1.6,'-3 72C-46 155 47 151 -12 224Q-48 276 1 322');
    p(dark,'-1 65C-53 27 -84 -45 -16 -65C43 -87 90 -4 -1 65M0 61L7 75H-8Z');
    p(col,'-3 60C-52 19 -76 -45 -15 -65C36 -81 67 -13 -3 60Z');
    p(light,'-31 -19Q-38 -20 -34 -34Q-31 -42 -21 -48Q-8 -55 -9 -44Q-29 -31 -26 -21Q-27 -17 -31 -19Z');
    dot(light,-31,-9,3);end();
  }
  balloon(1509,96,1.18,10,'#e69841','#d0733e','#ffe3a1');
  balloon(872,157,.8,-18,'#f49148','#d06643','#ffd19a');
  balloon(1403,165,.97,-12,'#61bac3','#468b9b','#c4e4cd');
  balloon(1489,197,.85,14,'#df6763','#bf4b4d','#ffc4a8');
  for(let k=0;k<113;k++) {
    let x=r(682,1602),y=r(5,392);
    if(x>998&&x<1317&&y<150)continue;
    group(x,y,r(5,13)/10,r(0,180));p(pick([ivory,cherry,teal,syrup,gold,sea]),'-3 -6H4L3 6H-2Z');end()
  }
  for(const s of [[1048,103,1.01],[916,211,.72],[1275,132,.78],[1361,249,.72],[978,82,.67],[813,187,.48]])glint(...s);
  rect('#f9d99c',0,305,1600,98);
  group(0,0,1,0,1,.41);
  for(let x=714;x<1801;x+=58)p(milk,`${x} 305h25l${(x-1136)*.27} 98h-29Z`);
  for(let j of [314,335,362,396])rect(milk,0,j,1600,(j-295)*.1+6);end();
  dot('#dfa16e',1167,347,216,37);
  // Party gift
  group(1391,263,1,5);
  rect('#c95e4e',-52,0,104,78);rect('#e2785c',-27,0,78,78);rect('#9b4140',-52,0,104,18);
  rect('#e4744d',-59,-9,117,21);rect('#eb9962',-34,-9,92,21);
  rect('#fbd365',1,-9,17,87);l('#bc5547',9,'8 -10Q-14 -56 -32 -30Q-46 -11 8 -10Q28 -58 45 -27Q53 -9 8 -10');
  l('#ffd468',7,'6 -10Q-13 -56 -31 -34Q-45 -14 6 -10Q29 -63 46 -32Q53 -12 6 -10');end();
  // Spun cream plate and sponge
  group(1153,0);
  dot('#b97352',0,326,186,42);dot('#b9d7ce',0,320,189,41);dot(frost,0,315,192,40);dot('#f2cead',0,312,171,34);
  p(grad('cream',[vanilla,frost,'#ffeed2','#eab688'],'x2="1" y2="0"'),'-140 186H140V303C136 346 -130 351 -140 302Z');
  p(peach,'-140 237C-109 278 113 285 140 237V253C120 294 -122 294 -140 251Z');
  p('#ed8863','-140 260C-113 300 116 297 140 260V267C120 309 -115 307 -140 268Z');
  p('#f7c58c','-140 272C-101 320 120 307 140 272V298C114 342 -111 345 -140 298Z');
  for(let j=0;j<31;j++){
    let x=r(-135,134),y=Math.round(288+27*Math.sqrt(1-x*x/(140*140)));
    dot(pick(['#d88859','#ffdfa3','#fff1bf']),x,y+r(-6,6),r(1,2))
  }
  // Hand-piped icing
  p('#efcfaa','-144 187V221Q-135 247 -125 222Q-114 202 -110 241Q-103 263 -89 238C-85 217 -57 224 -50 248C-41 270 -14 272 -11 231C-6 221 9 221 14 242Q28 262 42 234Q62 208 65 250Q74 274 89 250L94 226Q104 205 114 228Q127 252 142 218L144 188Z');
  p(frost,'-144 182V216Q-135 242 -125 216Q-114 196 -110 235Q-103 257 -89 232C-85 211 -57 218 -50 242C-41 264 -14 266 -11 225C-6 215 9 215 14 236Q28 256 42 228Q62 202 65 244Q74 268 89 244L94 220Q104 199 114 222Q127 246 142 212L144 183Z');
  dot(frost,0,184,144,36);dot(vanilla,0,182,127,28);
  function rosette(x,y,s) {
    group(x,y,s);
    p('#eac8a2','-17 -3Q-24 12 1 13Q27 10 18 -3Q14 -14 -1 -23Q-5 -15 -17 -3Z');
    p(frost,'-19 -4Q-22 9 2 9Q23 8 18 -3Q14 -12 -1 -23Q-5 -15 -19 -4Z');
    p('#ffe7c4','0 -18Q-1 -11 -10 -7Q-16 -4 -7 6Q-12 0 -3 -7ZM1 -21Q11 -13 12 -2Q13 6 3 8Q11 -6 1 -21Z');end()
  }
  function berry(x,y,s,ang) {
    group(x,y,s,ang);
    p(maroon,'-17 -12C-15 -34 20 -32 22 -11Q23 10 0 28Q-22 5 -17 -12Z');
    p('#e75242','-19 -12C-15 -34 18 -30 17 -10Q17 12 -2 25Q-23 2 -19 -12Z');
    p('#fc8a65','-15 -8Q-14 -20 -4 -20L-10 -6Z');
    for(let [x,y] of [[-12,0],[-4,-9],[6,-12],[10,-2],[-3,6],[1,16]])dot('#ffe88c',x,y,1.4,2.4);
    p(teal,'1 -20Q-16 -13 -24 -18L-9 -26L-13 -36L2 -28L11 -37L10 -26L25 -24L14 -18L2 -19L0 -11Z');
    p(olive,'-16 -18L-1 -23L-9 -27ZM4 -24L9 -32V-24L19 -23L10 -20Z');end()
  }
  for(let x=-110;x<130;x+=36)rosette(x,167,.98);
  function candle(x,y,len,col,tilt) {
    group(x,y,1,tilt);
    rect(col,-7,-len,14,len,1);for(let dy=-len+4;dy< -9;dy+=17)p(milk,`-7 ${dy}l14 -4v5l-14 5Z`);
    group(0,-len);
    l(cocoa,2,'0 0V-9');
    p('#ec6827','0 -8Q-18 -14 -7 -28Q-1 -34 -1 -44Q22 -20 0 -8Z');
    p('#ffd155','0 -8Q-14 -15 -4 -25L0 -34Q11 -22 0 -8Z');
    dot(ivory,0,-15,3,6);end();end()
  }
  candle(-90,176,56,teal,-8);candle(-45,171,77,cherry,-4);candle(0,169,92,gold,0);candle(45,171,77,sea,5);candle(90,176,56,cherry,9);
  for(let x=-120;x<142;x+=40){let y=197-18*Math.pow(x/120,2);rosette(x,y,1)}
  for(let [x,y,a] of [[-98,176,-16],[-58,186,11],[-6,193,-7],[54,186,7],[99,176,22]])berry(x,y,.79,a);
  for(let j=0;j<23;j++){let a=Math.PI*j/22;rosette(137*Math.cos(a),299+31*Math.sin(a),.69)}
  end();
  dot('#d78d67',925,349,39,7);berry(921,329,.83,-117);
  dot('#d78d67',1353,368,32,6);berry(1350,352,.73,125);
  for(let n=0;n<13;n++){let x=r(765,1539),y=r(344,408);if(x<1313&&x>989&&y<370)continue;group(x,y,1,r(-18,29));rect(pick([cherry,teal,ivory,cocoa]),-7,-2,12,5);end()}
}

function exam(){
  reset(7);
  const cream='#fff7d6',ocean='#366b8c',denim='#244968',sky='#85cedb',window='#fefbf0',glass='#c3e0df',sand='#ffd788',wood='#deb684',ochre='#bd7242';
  rect(grad('sky',['#77badd','#bfdfeb','#ffefca']),0,0,1600,301);
  dot('#fff0c8',1214,118,97);
  cloud(1342,121,1.13,ivory,.94);cloud(913,132,.95,ivory,.86);cloud(747,58,.61,ivory,.72);cloud(1096,87,.37);
  bird(1291,50,.41,-8,denim);bird(1314,37,.22,-4,denim);
  ridge('#a4c9ca',[[0,129],[554,147],[679,165],[785,143],[812,159],[873,172],[929,166],[1010,188],[1103,153],[1140,179],[1223,164],[1312,177],[1409,143],[1533,175],[1600,125]],.49);
  for(let k=0;k<41;k++) {
    let x=r(634,1577),y=r(167,224),c=pick(['#92b7bf','#a6cbca','#d7ded0']);
    rect(c,x,y,r(26,68),122);
    if(k%4===0)rect(c,x+10,y-8,r(10,20),10);
  }
  // Clock tower and campus
  group(1192,60);
  rect('#f5d7a6',-137,132,275,79);rect('#d29a7b',-139,126,278,14);
  p('#b3553e','-149 128L-130 109H130L146 128Z');
  for(let i=-125;i<135;i+=24)rect(ocean,i,146,12,33,5);
  rect('#f8dfad',-39,40,78,136);rect('#ddaa7a',17,41,22,153);
  p('#dd9d70','-50 47H50L37 57H-40Z');
  p('#487a89','-53 47L-32 30Q-13 9 0 -22Q11 8 32 30L53 47Z');
  p(denim,'0 -22Q14 25 53 47L13 47Z');l(denim,2,'0 -31V-16');
  dot(sand,0,-33,4);rect(window,-49,46,98,5);
  dot(ochre,-4,85,27);dot(ivory,-4,85,23);
  for(let a=0;a<360;a+=30){group(-4,85,1,a);l('#a5754e',1.8,'0 -19V-17');end()}
  l(denim,3.2,'-14 79L-4 85L8 74');dot(denim,-4,85,3);
  rect(milk,-45,116,90,6);
  for(let x=-25;x<31;x+=19)rect(ocean,x,128,9,28,4);
  end();
  for(let k=0;k<20;k++){let x=r(640,1589),y=r(201,261);spray(x,y,54,33,40,[kelp,olive,grass,'#78aaa0'])}
  // Sunlight through the window
  rect(window,0,258,1600,35);rect(glass,0,250,1600,6);
  for(let x of [690,1353]){rect(window,x,-1,19,259);rect(glass,x+19,-1,7,253)}
  p('#bfdacf','1540 -4Q1491 77 1522 173L1567 284H1607V-4ZM711 -4Q742 112 657 256H312V-4Z');
  p(ivory,'1423 -4Q1497 143 1552 229L1544 131L1597 244V-4ZM863 -4Q834 65 764 117Q738 180 604 263H88V-4Z');
  p('#d5e5dd','1441 -4Q1483 91 1515 133Q1486 56 1485 -4ZM1559 -4Q1535 104 1592 181Q1571 115 1599 36V-4ZM834 -4Q793 39 753 68L817 -4Z');
  // Paper airplane and loop
  body+='<path d="M676 74C670 167 921 187 889 87C869 28 768 129 949 101" stroke="#fffdf2" stroke-width="3.3" stroke-linecap="round" stroke-dasharray="8 11" fill="none"/>';
  group(1009,74,1,-14);
  p(ivory,'-75 -19L77 -14L-26 45L-33 4Z');
  p('#699cad','-33 4L77 -14L-26 45Z');
  p('#bddcd9','-12 16L-26 45L15 2Z');
  p(cream,'-12 16L77 -14L-5 31L-54 16L-49 10Z');end();
  // Maple desktop and shadows
  rect(grad('wood',['#ffe2a7','#efc585']),0,284,1600,116);rect('#cc9e6d',0,280,1600,6);
  for(let k=0;k<110;k++)dot(pick(['#f8d89a','#efbd7e','#efc383']),r(450,1644),r(286,407),r(7,51),r(5,11)/10);
  p('#dda676','1297 300L1442 284L1599 345L1599 373L1324 366L1272 342Z');
  p('#ffedbd','802 285L983 285L784 400H510ZM1391 284H1430L1288 400H1234Z');
  // Desk plant
  group(1396,247,.92);
  for(let [dx,dy,a,s,co,shade] of [[3,-59,10,1.08,olive,grass],[56,-26,55,1.11,teal,kelp],[-64,-37,-57,1.07,kelp,olive],[-28,-76,-24,1.26,teal,olive],[34,-78,36,1.18,pine,kelp],[55,-1,79,.93,olive,grass],[-10,-29,-18,1.01,teal,olive]]) {
    l(pine,4,`0 20Q${dx*.45} ${dy*.4} ${dx} ${dy}`);
    group(dx,dy,s,a);
    p(co,'0 0Q-25 -10 -25 -32Q-21 -57 0 -77Q30 -55 27 -30Q27 -3 0 0Z');
    p(shade,'0 0Q-25 -10 -25 -32Q-21 -57 0 -77Z');
    l('#c1cd7d',1,'0 1V-67');end()
  }
  p('#e2744c','-52 -14L51 -14L39 65Q0 76 -39 65Z');
  p('#ad563c','26 -14H51L39 65L17 69Z');rect('#f19157',-58,-18,116,19,5);
  l(milk,4,'-35 17H35M-35 26H35');end();
  // Pencil cup
  group(941,249,1);
  dot('#bd8d65',17,55,77,10);dot(denim,0,-12,46,12);
  for(let [x,y,ang,col] of [[-12,7,-16,orange],[0,13,1,denim],[18,17,21,teal],[8,3,9,amber]]) {
    group(x,y,1,ang);rect(col,-7,-105,14,103,1);rect('#fff1c2',-5,-102,2,95);
    p('#eab282','-7 -105L0 -124L7 -105Z');p(ink,'-2 -118L0 -124L2 -118Z');end()
  }
  p('#4c8fa9','-47 -12Q0 1 46 -12L40 51Q0 67 -40 51Z');p(ocean,'20 -8L46 -12L40 51L18 57Z');
  for(let x=-34;x<36;x+=15)l('#80bec7',3,`${x} 0V43`);end();
  // Hardcover books, loose bookmarks and page edges
  function book(x,y,w,h,c,a,rev){
    group(x,y,1,a);rect(c,-w/2,0,w,h,5);
    rect(cream,-w/2+(rev?0:15),5,w-15,h-10,3);
    for(let k=0;k<3;k++)l('#d6c5a8',1.3,`${r(-w*.39,2)} ${10+k*5}h${r(50,w*.44)}`);
    if(rev){rect(c,-w/2,0,w-25,h,4);rect(cream,-w/2+13,7,25,h-14,1);rect(sand,w/2-42,1,4,h-2);rect(sand,w/2-49,1,3,h-2)}
    else p(c,`${w*.3} 17h16v27l-8 -7l-8 7Z`);
    end()
  }
  p('#c6936e','996 336L1322 331L1434 355L1121 366Z');
  book(1165,302,295,40,denim,-1,true);book(1178,273,258,32,'#d86543',0,false);
  
  book(1155,234,268,43,teal,1,true);book(1148,203,251,34,ochre,-1,false);
  // Open exercise book
  p('#3f636d','852 315L1017 319L1130 307L1191 378L1019 390L793 369Z');
  p('#e8cfaa','853 311L994 304L1127 309L1183 371L1017 385L800 365Z');
  p(ivory,'853 306Q960 285 1006 324Q1070 293 1125 306L1173 364Q1081 355 1018 382Q951 350 814 359Z');
  p('#f4e6cd','975 306L1006 324L1050 307Q1010 331 1018 380Z');
  for(let j=0;j<6;j++){l('#bcd4d0',1.5,`${856-j*4} ${313+j*7}q78 -11 122 6`);l('#bcd4d0',1.5,`1042 ${324+j*7}q46 -16 ${77+j*6} -10`)}
  p(orange,'1007 320L1019 381L1009 400L1006 387L994 394L1008 376Z');
  group(1270,372,1,-6);rect(orange,-79,-5,173,11,2);rect(cream,79,-5,7,11);rect(carmine,86,-5,15,11,3);
  p('#f6dfb1','-79 -5L-103 0L-79 6Z');p(denim,'-96 -2L-103 0L-96 2Z');end()
}

async function generate() {
  const names=['love','birthday','exam'];
  const scenes=[love,birthday,exam],bg=[[255,246,241],[255,249,232],[243,249,246]];
  const shots=[];
  for(let [i,paint] of scenes.entries()){
    paint();const src=svg(3600,900);write(names[i]+'.svg',src);
    const buf=await sharp(Buffer.from(src)).resize(2560,640).removeAlpha().raw().toBuffer();
    const blend=(v)=>v<0?0:v>1?1:v*v*(3-2*v);
    for(let y=0;y<640;y++)for(let x=0;x<2560;x++){
      const f=x/2560,h=y/640,t=blend((f-.392+h*.012)/.193),index=(y*2560+x)*3;
      const grain=(random()+random()+random()-1.5)*(4+10*t);
      for(let k=0;k<3;k++)buf[index+k]=Math.max(0,Math.min(255,Math.round((1-t)*(bg[i][k]-h*4)+t*buf[index+k]+grain)));
    }
    const png=await sharp(buf,{raw:{width:2560,height:640,channels:3}}).png().toBuffer();
    fs.writeFileSync(output(names[i]+'.png'),png);
    shots.push({input:await sharp(png).resize(1200,300).png().toBuffer(),top:i*315,left:0});
    shots.push({input:await sharp(png).extract({left:1412,top:0,width:910,height:640}).resize(232,164).png().toBuffer(),top:i*315+5,left:1218});
    shots.push({input:await sharp(png).extract({left:824,top:0,width:1476,height:640}).resize(232,101).png().toBuffer(),top:i*315+186,left:1218});
  }
  await sharp({create:{width:1465,height:scenes.length*315,channels:3,background:'#e9ece9'}}).composite(shots).png().toFile(path.join(__dirname,'new-samples.png'));
}

generate().catch(e=>{console.error(e);process.exitCode=1});
