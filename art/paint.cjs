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

function coast(){
  reset(1);
  rect(grad('horizon',['#83c6d9','#b7e0e3','#fce8bf']),0,0,1600,267);
  dot('#f7edba',968,137,66);dot('#ffdd93',968,137,62);
  cloud(1321,107,.72);cloud(1478,71,1.28);cloud(667,100,1.08);cloud(873,177,.58,ivory,.98);
  p('#fffbec','780 146L994 154L1042 151L944 157L781 153ZM1090 146L1157 145L1268 153H1200Z');
  ridge('#afcdd0',[[0,120],[449,210],[644,147],[746,207],[783,204],[834,229],[952,240],[974,227],[1033,230],[1094,197],[1125,199],[1180,179],[1270,222],[1427,124],[1600,165]],.5);
  ridge('#84b2be',[[0,195],[521,210],[641,171],[694,196],[780,209],[809,215],[827,229],[880,228],[904,241],[958,251],[1058,237],[1117,204],[1154,211],[1200,173],[1280,226],[1420,213],[1600,156]],.37);
  ridge('#649eac',[[0,225],[600,257],[870,265],[990,263],[1047,243],[1092,242],[1182,211],[1248,245],[1372,222],[1600,198]],.47);
  water(253,'#79c6cb','#2c92ab',[ivory,'#b7e6d8','#47aab5','#97d5ce',sea,'#b7e6d8','#72c1c9'],1178,1.43);
  for(let j=0;j<43;j++){let y=r(257,400),x=960+r(-83,72)*(y-195)/205;dot(pick([milk,'#fff5c2','#a1ded7']),x,y,r(3,19),r(5,13)/10)}
  sail(900,324,.58);sail(988,281,.21);glint(907,349,.74);glint(1010,312,.56);
  bird(1010,96,.63,14);bird(1055,79,.43,-9);bird(922,71,.33,-7);bird(1347,148,.52,17);bird(1382,133,.32,-6);
  p('#e5f4d9','917 354L1046 320L1028 316L1162 277H1600V400H1040L992 386H1062L994 363Z');
  p('#709198','950 349L994 328L1027 326L1056 301L1159 246L1234 244L1316 230L1399 196L1600 188V407H1037L1079 373L1002 345Z');
  p(ink,'962 347L1016 321L1004 339L1053 333L1093 278L1138 268L1095 340L1171 290L1294 271L1421 286V410H1021L1116 357L1042 357L1077 342Z');
  p('#3c7280','1040 320L1054 300L1097 275L1079 306L1064 303ZM1114 333L1167 257L1196 251L1151 314ZM1182 336L1211 281L1261 246L1233 312ZM1076 386L1112 354L1175 321L1142 358Z');
  p(olive,'1034 314Q1089 262 1155 242L1256 228L1301 210L1428 184L1479 185L1600 145V217L1199 288L1163 273L1105 280Z');
  for(let x=1276;x<1614;x+=19){let y=210-(x-1276)*.255;dot(pick([teal,kelp,pine]),x,y,r(15,34),r(15,33))}
  for(let x=1264;x<1614;x+=42){let y=231-(x-1264)*.21;spray(x,y,49,26,29,[olive,kelp,grass])}
  p(grass,'1060 288Q1121 251 1191 239Q1270 243 1427 201L1600 190L1600 269L1317 285L1162 268Z');
  p('#e8d297','1155 248Q1272 233 1470 282L1414 311Q1304 253 1155 248');
  // Keeper's cottage
  group(1244,174);
  rect(cream,-23,17,73,43);rect('#c3d8cc',29,18,21,42);
  p(carmine,'-28 20L-10 1H36L56 20Z');p(rust,'18 20L31 1H36L56 20Z');
  rect(ink,-4,33,11,25);rect(ink,14,31,9,11);rect(seaDark,37,33,7,13);
  rect(ivory,5,-5,8,13);rect(rust,3,-8,12,4);end();
  // The beacon
  group(1189,35,.91);
  p(cream,'-31 69H31L53 229H-53Z');
  p('#c9d8d3','6 69H31L53 229H13Z');p('#a6bab5','24 69H31L53 229H42Z');
  p('#dd5141','-36 99H36L42 142H-42ZM-47 181H47L53 224H-53Z');
  p('#b44437','9 99H36L42 142H10ZM12 181H47L53 224H15Z');
  p(carmine,'-40 63H40L34 79H-34Z');p(ink,'-45 59H45V65H-45Z');
  rect(ink,-23,28,46,32);rect(amber,-19,33,38,19);rect(ivory,-8,33,13,19);
  for(let x of [-11,5])rect(ink,x,30,3,22);
  l(ink,2,'-42 62V47H42V62');for(let x=-35;x<41;x+=10)rect(ink,x,46,2,14);
  p(carmine,'-29 30Q-15 12 0 12Q16 12 29 30Z');p(rust,'0 12Q16 12 29 30H9Q9 18 0 12Z');
  rect(ink,-30,27,60,4);l(ink,2.2,'0 0V13');dot(ink,0,2,3);
  for(let y of [82,111,155]){rect(ink,-14,y,8,13,1);rect(ink,-15,y+12,11,2)}
  rect(ink,-19,199,18,29,5);rect(ink,-19,212,18,18);
  rect('#44616b',-58,224,116,8);
  end();
  p(teal,'1058 378L1094 349L1176 303L1307 241L1458 223L1600 186V408H1036Z');
  for(let j=0;j<94;j++){let x=r(1065,1560),y=363-Math.min(120,(x-1065)*.47);dot(pick([teal,kelp,olive]),x,y-r(1,19),r(3,16))}
  p(grass,'1041 401L1136 337L1288 277Q1425 224 1600 235V422H998Z');
  p(olive,'1087 401Q1213 353 1261 315L1422 277Q1521 253 1600 240V410Z');
  p(pine,'1057 418Q1316 313 1459 293L1600 274V401Z');
  p('#b7deda','907 397L983 379L955 394L1018 381L1054 357L1035 379L953 400Z');
  for(let j=0;j<51;j++){let x=r(1034,1598),y=398-Math.min(96,(x-1034)*.26)+r(-4,34);clump(x,y,r(3,10)/10)}
  bough(1404,400,.94,[pine,teal,kelp,olive],22);bough(1495,347,1.3,[pine,teal,olive,grass],-29);
  for(let j=0;j<52;j++){let x=r(1119,1572);blossom(x,r(396-(x-1080)*.22,409),r(2,9)/10,pick([[milk,orange],[milk,amber],[lime,orange],[amber,rust]]))}
}

function peaks(){
  reset(2);
  rect(grad('sky',['#8abbc4','#cbe0d6','#ffedc9']),0,0,1600,280);
  dot('#fff5c9',916,122,67);dot('#fedc96',916,122,63);
  cloud(1471,78,1.07);cloud(763,124,.75);cloud(1268,87,.53);cloud(854,155,.63,ivory,.72);
  ridge('#b8ccc2',[[0,141],[543,69],[621,129],[717,112],[886,185],[931,172],[1011,194],[1130,149],[1318,122],[1459,179],[1535,117],[1600,133]],1.04);
  ridge('#86a9b0',[[0,94],[708,203],[879,177],[989,215],[1146,101],[1189,126],[1264,88],[1345,157],[1417,121],[1490,162],[1600,104]],1.24);
  p('#fff5d9','1222 116L1267 84L1281 103L1295 108L1322 140L1294 125L1288 119L1283 129L1263 104L1247 121L1251 110L1214 132Z');
  // Snow glows on the morning ridge.
  ridge('#71949f',[[648,267],[922,218],[1008,168],[1027,159],[1090,87],[1101,85],[1142,40],[1167,73],[1188,80],[1212,114],[1230,120],[1255,153],[1304,166],[1412,259],[1599,312]],1.02);
  p('#477583','1143 42L1168 69L1189 79L1215 116L1231 122L1256 150L1307 171L1359 211L1314 211L1262 190L1234 157L1228 162L1253 197L1215 174L1193 137L1172 118L1190 164L1157 138L1145 114L1158 123L1131 76Z');
  p('#fff4d9','940 208L1005 166L1028 159L1085 85L1101 82L1141 38L1165 68L1187 79L1223 133L1181 96L1173 98L1143 65L1130 88L1131 104L1123 101L1111 132L1100 122L1079 142L1081 124L1056 142L1067 120L1023 176L1028 166Z');
  p('#d7dbca','1141 38L1170 72L1188 79L1214 113L1223 133L1181 96L1172 98L1144 66L1144 87L1121 122L1130 87ZM1062 157L1105 85L1102 96Z');
  p('#efdbb8','1076 141L1028 199L1037 180L1005 196L1045 167L1057 150ZM1094 162L1144 85L1120 125L1124 127L1109 151Z');
  bird(940,88,.46,-7);bird(986,74,.28,-3);bird(904,61,.3,15);
  cloud(1290,166,1.07,'#ffffee',.39);
  ridge('#74969c',[[0,144],[620,161],[689,147],[725,172],[798,176],[889,208],[995,219],[1046,202],[1135,197],[1193,189],[1264,187],[1361,162],[1427,170],[1556,106],[1600,97]],.99);
  ridge('#568989',[[0,242],[657,200],[820,207],[942,237],[1120,223],[1290,204],[1434,142],[1600,123]],.86);
  p('#cbd7bc','735 259Q962 201 1165 232T1600 210V400H701Z');
  p('#f1d8a7','540 254H1281L1214 269L1271 318L953 337Z');
  p('#8bb7af','800 262H1309L1207 291L1213 307L803 340Z');
  p('#ffe7b0','870 264H1087L1067 268L1105 274L1069 276L1130 282L1037 286L917 279L955 272L887 270Z');
  forest('#4b827d',[[444,241],[626,161],[758,195],[808,232],[924,249],[979,254]],21,2,'L924 259L965 262L902 273L744 302L444 345Z');
  forest('#407572',[[1085,273],[1221,245],[1341,189],[1514,142],[1600,105]],23,2,'V320L1445 338L1085 273Z');
  ridge(olive,[[0,295],[886,307],[1036,291],[1138,295],[1269,267],[1521,208],[1600,196]],.43);
  p('#d6d38c','781 326L933 307L1095 292L1304 257L1235 284L1135 302L1181 305L1103 313L1016 319Z');
  p('#f9dcaa','1061 298Q1231 300 1112 323Q1059 332 1095 362L1027 357Q1008 333 1087 318Q1206 298 1061 298Z');
  forest('#24565b',[[1182,326],[1273,304],[1387,270],[1587,191]],64,6);
  forest('#346e65',[[375,257],[689,263],[881,323],[1060,364],[1215,392]],36,3,'L1331 420H375Z');
  p('#305d52','515 335Q810 300 1050 367Q1153 410 1318 322L1600 264V404H448Z');
  for(let x of [661,718,749,866,922,1192,1238,1309,1346,1462,1521,1578]){
    const y=x<1151?357:360-(x-1185)*.23,h=x<1151? r(42,125):r(90,170);
    tree(x,y,h,'#38705d','#205558')
  }
  tree(1418,326,246,'#275953','#1c474a');tree(1297,361,162,'#296059','#1b4c4b');tree(813,376,145,'#396459','#205558');
  p('#163f46','1073 407L1247 353L1329 309L1466 302L1545 248L1600 258V409Z');
  for(let j=0;j<21;j++){let x=r(1169,1600);clump(x,r(352,406),r(4,11)/10,[pine,teal,kelp,olive])}
  for(let j=0;j<29;j++)blossom(r(1147,1609),r(357,402),r(3,7)/10,pick([[ivory,orange],[amber,rust]]))
}

function dusk(){
  reset(3);
  rect(grad('sky',['#c19899','#efad88','#ffdc99']),0,0,1600,253);
  dot('#ffcc8a',961,185,100);dot('#fff3c4',961,185,92);
  cloud(1476,127,.78,'#ffddb0',.66);cloud(753,128,1.32,'#ffefc8',.56);
  cloud(1293,50,.72,'#ffe8c9',.43);cloud(1060,114,.41,'#ffe8c9',.86);
  p('#ffc895','560 170L682 156L837 179L928 181L871 185L674 180ZM1337 151L1488 128L1600 147L1600 161Z');
  ridge('#e89770',[[0,109],[528,137],[720,193],[803,201],[901,225],[987,220],[1051,209],[1167,215],[1280,182],[1367,174],[1421,146],[1556,164],[1600,152]],.48);
  ridge('#bb7970',[[0,107],[612,199],[736,186],[820,216],[923,231],[1000,222],[1100,227],[1336,187],[1450,181],[1525,132],[1600,127]],.41);
  ridge('#966573',[[0,100],[560,154],[767,226],[921,240],[1067,231],[1165,228],[1250,207],[1341,218],[1415,189],[1593,178],[1600,157]],.4);
  water(239,'#ffba77','#987179',['#ffcb90','#f9b173','#ffd69c','#ca8072','#b47d77'],1500,1.2);
  for(let j=0;j<92;j++){const y=r(240,416),s=1-(y-240)/320;dot(pick([ivory,'#ffe2a6','#ffd488']),965+r(-66,69)*s,y,r(5,42)*s,r(6,18)/10)}
  glint(952,351,.97);glint(1007,307,.53);
  bird(853,83,.53,12,'#7d595e');bird(916,65,.31,-17,'#7d595e');bird(1001,104,.62,5,'#7d595e');
  function balloon(x,y,s,cols=[rust,orange,milk,'#e5ab68']){
    group(x,y,s);
    p('#734944','-10 93L-7 106H7L10 93Z');
    l('#734944',1.7,'-6 96L-13 73M6 96L13 73');
    p(cols[0],'0 -83C-65 -83 -83 -23 -51 21Q-35 39 -14 76H14Q32 41 51 21C84 -22 65 -83 0 -83Z');
    p(cols[2],'0 -83C-55 -82 -70 -30 -42 16Q-22 47 -11 76H11Q23 44 42 16C70 -30 53 -81 0 -83');
    p(cols[1],'0 -83C-39 -80 -49 -32 -31 18L-7 76H7L30 19C51 -28 38 -81 0 -83');
    p(cols[2],'0 -83C-23 -81 -25 -28 -17 12L-4 76H4L16 14C28 -27 21 -81 0 -83');
    p(cols[1],'0 -83Q-13 -55 -2 76H2Q12 -42 0 -83');
    group(0,0,1,0,1,.24);
    p('#783943','2 -83C67 -83 83 -21 51 21Q27 52 14 76H0Q42 1 30 -41Q22 -71 2 -83Z');end();
    p(cols[0],'-52 19Q0 33 52 19L41 34Q1 45 -41 34ZM-20 65H20L14 76H-14Z');
    l('#734944',3,'-9 93H9');end()
  }
  balloon(1178,117,.99,['#a4392e','#d9523a','#fff3cb','#f2bd61']);
  balloon(1372,139,.49,['#755070','#987091','#ffe0a1']);
  balloon(1047,184,.26,['#9a4c4c','#af5a52','#feda91']);
  forest('#674f5d',[[1114,264],[1191,249],[1300,234],[1453,215],[1536,189],[1600,159]],22,5,'V298L1441 300L1114 264Z');
  forest('#615062',[[0,194],[545,174],[792,244],[892,253]],23,3,'L761 269L837 286L678 309L732 316L506 378L0 399Z');
  p('#db8b76','1145 268L1263 268L1358 259L1600 260L1600 316L1260 306L1192 297L1386 294L1131 279L1224 275Z');
  p('#655365','0 338L691 313L746 345L850 362L709 369L742 382L891 398L903 420H0Z');
  p('#374d5e','1238 321L1349 298L1441 250L1560 247L1600 193V400H1353Z');
  for(let x of [1324,1362,1423,1462,1528,1586])tree(x,311,x-1265-(x>1450?55:0),'#453f51');
  p('#fbbb89','1241 317L1203 328L1268 331L1222 339L1380 351L1320 324L1432 298Z');
  p('#433747','1004 416Q1146 359 1210 363L1351 312L1467 299L1600 219V410Z');
  for(let j=0;j<26;j++){const x=r(1166,1606);clump(x,385-(x-1166)*.2+r(-14,6),r(2,11)/10,['#423849','#644055','#824957','#ac5a54'])}
  for(let j=0;j<12;j++){
    let x=r(1232,1470),y=394-(x-1232)*.19,h=r(34,102);group(x,y,1,r(-22,21));
    l('#a45d5c',2,`0 0Q-3 -18 0 -${h}`);dot('#efab74',0,-h,3,11);end()
  }
}

function spring() {
  reset(4);
  rect(grad('sky',['#9dd0d4','#cee4d5','#ffebbf']),0,0,1600,285);
  dot('#fff3c4',1213,135,74);
  cloud(1264,174,.6);cloud(792,145,1.26);cloud(1113,97,.52);
  bird(1172,146,.44,-12);bird(1143,161,.27,12);bird(1068,106,.35,-8);
  ridge('#a1c4b8',[[0,192],[587,171],[707,223],[810,212],[935,245],[1114,188],[1186,218],[1301,203],[1368,164],[1512,196],[1600,139]],.73);
  ridge('#83a99c',[[0,199],[563,166],[801,248],[863,226],[935,233],[988,219],[1034,229],[1209,244],[1349,201],[1493,170],[1600,117]],.51);
  p('#b1c889','0 216Q475 165 778 239Q938 271 1215 241Q1358 213 1600 201V400H0Z');
  ridge('#76a687',[[0,280],[761,256],[885,276],[996,264],[1112,239],[1278,222],[1420,189],[1600,186]],.32);
  for(let j=0;j<67;j++){
    let x=r(774,1600),y=256-(x-997)*.09;
    dot(pick([olive,kelp,teal,'#679e78']),x,y,r(7,27),r(11,27));
  }
  p('#c5cf7e','0 248Q761 254 889 289Q1062 245 1187 258Q1467 221 1600 232V400H0Z');
  p('#9bbd70','524 310Q884 253 1064 287Q1130 312 1187 293L1275 256Q1368 245 1600 271V400H485Z');
  p('#ead39c','1182 258Q1023 255 1008 302Q1127 266 1161 314Q1140 335 838 366L623 417H1017Q1364 332 1180 297L1067 289Q1117 261 1182 258');
  for(let j of [772,821,846,1098,1114,1276,1297,1328]){let y=j>1000?264:271;dot(teal,j,y-34,12,r(33,51));dot(kelp,j-4,y-43,9,28)}
  // Diamond kite
  l('#93755f',1.4,'943 133C909 188 1090 145 1031 264');
  group(956,90,.85,16);p(carmine,'0 -50L43 -9L0 54L-43 -9Z');p(ivory,'0 -50V54L43 -9H-43Z');
  l(rust,1,'0 -50V54M-43 -9H43');end();
  l(carmine,2.4,'943 133Q909 136 910 157Q910 183 891 176T859 213');
  p(carmine,'896 144L920 161V141L898 152ZM854 174L878 197L878 176L858 192Z');
  group(1184,231);
  rect('#fbf3d8',-44,-32,104,63);rect('#e0d6b9',-60,-32,40,63);
  rect(rust,24,-65,11,29);rect('#fff3d6',23,-66,14,5);
  p(carmine,'-72 -27L-42 -66H36L68 -25Z');p(rust,'-73 -26L-43 -67L-12 -26Z');p('#e4d7bd','-59 -31L-43 -54L-21 -29Z');
  p('#c5bc99','-22 -28H60V-20H-22Z');
  rect(ink,-51,-9,17,32);rect(ink,-8,-7,20,37);rect(teal,25,-9,21,22);rect(ink,25,-9,19,19);
  l(ivory,1.9,'36 -9V11M25 2H45M-44 -8V20M-51 1H-35');end();
  for(let k=0;k<2;k++){
    let x=k===0?843:1228,y=k===0?306:285;
    group(x,y,1,k===0?-5:-1);
    for(let j=0;j<7;j++)rect(milk,j*36,0,5,29,1);
    rect(milk,0,5,222,4);rect('#f1e2c4',0,18,222,3);end()
  }
  // Cherry branches
  l('#725d51',27,'1454 417Q1446 283 1485 214Q1541 119 1568 -7');l('#725d51',18,'1478 238Q1476 142 1329 99');
  l('#725d51',9,'1481 194L1395 128L1384 53M1470 211Q1420 149 1309 165M1495 200Q1543 148 1609 152');
  l('#725d51',4,'1390 106Q1290 80 1247 112M1380 162Q1331 164 1297 201');
  const sakura=['#d47b77','#ee9c90','#f7b4a5','#f8c1ac','#f9cabb'];
  for(let [x,y,s] of [[1243,85,52],[1320,83,69],[1465,40,96],[1364,29,92],[1534,63,100],[1399,128,47],[1322,164,39],[1573,120,76]]) {
    dot(sakura[1],x,y,s,s*.67);spray(x,y,s*1.2,s*.78,91,sakura);
    spray(x-12,y-25,s*.97,s*.56,48,sakura.slice(2));
    for(let j=0;j<39;j++)blossom(x+r(-s,s),y+r(-s*.66,s*.52),r(3,13)/10,[pick(['#faad9f','#ffd1c0','#ffebd5','#ffdacc']),orange])
  }
  for(let j=0;j<64;j++) {
    group(r(887,1609),r(124,374),1,r(-90,90));dot(pick(['#f9a899','#ffdacc','#f7bdad']),0,0,r(2,6),r(1,3));end();
  }
  p('#82aa6e','784 396Q792 365 1009 374Q1107 371 1270 334L1364 312L1600 253V415H702Z');
  p('#538969','996 406Q1228 387 1407 320L1600 286V402Z');
  for(let j=0;j<35;j++){let x=r(1103,1608);clump(x,430-(x-1103)*.215+r(-21,9),r(4,11)/10,[pine,kelp,olive,grass])}
  for(let j=0;j<92;j++){let x=r(748,1602);blossom(x,390-(x-1103)*.128+r(-34,40),r(3,10)/10,pick([[milk,orange],[milk,amber],['#f4a891',orange],[amber,rust]]))}
}

function icon(){
  reset(0);W=128;H=128;
  rect('#137664',0,0,128,128,31);
  rect('#fff9e9',20,28,88,80,13);
  rect('#05584e',34,19,16,25,8);rect('#05584e',78,19,16,25,8);
  rect('#fff9e9',37,15,10,26,5);rect('#fff9e9',81,15,10,26,5);
  rect('#137664',20,48,88,6);
  dot('#f18a36',64,81,13);
  for(let a=0;a<8;a++){group(64,81,1,45*a);l('#f18a36',4.5,'0 -18V-21');end()}
}

async function iconFiles(){
  icon();let frames=[];
  const src=svg(1024,1024);write('mark.svg',src);
  for(let px of [16,32,48,64,128,256]){
    const png=await sharp(Buffer.from(src)).resize(px,px,{kernel:'lanczos3'}).png().toBuffer();
    frames.push({px,png});if(px===128)fs.writeFileSync(output('mark.png'),png)
  }
  const header=Buffer.alloc(6+16*frames.length);header.writeUInt16LE(1,2);header.writeUInt16LE(frames.length,4);
  let offset=header.length;
  frames.forEach(({px,png},n)=>{let at=6+16*n;header[at]=header[at+1]=px%256;header.writeUInt16LE(1,at+4);header.writeUInt16LE(32,at+6);header.writeUInt32LE(png.length,at+8);header.writeUInt32LE(offset,at+12);offset+=png.length});
  fs.writeFileSync(output('app.ico'),Buffer.concat([header,...frames.map(f=>f.png)]))
}

async function generate(){
  await iconFiles();
  const thumbs=[],names=['coast','peaks','dusk','spring'],dimensions=[2560,640];
  const scenes=[coast,peaks,dusk,spring],bg=[[248,248,238],[244,248,239],[255,246,232],[253,248,239]];
  for(const [j,draw] of scenes.entries()) {
    draw();const src=svg(3200,800);write(names[j]+'.svg',src);
    const pixels=await sharp(Buffer.from(src)).resize(...dimensions).removeAlpha().raw().toBuffer();
    const blend=(v)=>v<0?0:v>1?1:v*v*(3-2*v);
    for(let y=0;y<640;y++)for(let x=0;x<2560;x++){
      const f=x/2560,h=y/640,t=blend((f-.377+h*.014)/.216),index=(y*2560+x)*3;
      const grain=(random()+random()+random()-1.5)*(4+10*t);
      for(let k=0;k<3;k++)pixels[index+k]=Math.max(0,Math.min(255,Math.round((1-t)*(bg[j][k]-h*4)+t*pixels[index+k]+grain)));
    }
    const buf=await sharp(pixels,{raw:{width:2560,height:640,channels:3}}).png().toBuffer();
    fs.writeFileSync(output(names[j]+'.png'),buf);
    thumbs.push({input:await sharp(buf).resize(1200,300).png().toBuffer(),top:318*j,left:0})
  }
  thumbs.push({input:fs.readFileSync(output('mark.png')),top:318*scenes.length,left:10});
  await sharp({create:{width:1200,height:scenes.length*318+135,channels:3,background:'#fefefe'}}).composite(thumbs).png().toFile(path.join(__dirname,'preview.png'));
}

generate().catch(e=>{console.error(e);process.exitCode=1});

