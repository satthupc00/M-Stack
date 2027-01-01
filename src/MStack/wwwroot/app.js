'use strict';
/* ---- nối với phần C# ---- */
const wv=chrome.webview,wait=new Map;let cid=0;
const call=(cmd,o)=>new Promise((ok,no)=>{const id=++cid;wait.set(id,[ok,no]);wv.postMessage({...o,id,cmd})});
const tell=(cmd,o)=>call(cmd,o).catch(e=>toast(e.message));
const on={};
wv.addEventListener('message',e=>{const m=e.data;if(m.id&&!m.type){const w=wait.get(m.id);wait.delete(m.id);if(w)m.err!=null?w[1](Object.assign(new Error(m.err),{locked:m.locked})):w[0](m.r);return}on[m.type]?.(m)});
addEventListener('error',e=>call('log',{text:`${e.message} @${e.lineno}:${e.colno}`}).catch(()=>{}));
addEventListener('unhandledrejection',e=>call('log',{text:'promise '+(e.reason?.stack||e.reason)}).catch(()=>{}));

const $=s=>document.querySelector(s),esc=s=>String(s).replace(/[&<>"']/g,c=>'&#'+c.charCodeAt(0)+';');
const P={info:'M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18zM12 11v5M12 8h.01',unzip:'M5 3h9l5 5v13H5zM12 8v8M8.5 12.5L12 16l3.5-3.5',zip:'M5 3h9l5 5v13H5zM9 3v2M12 5v2M9 7v2M12 9v2M9 13h3v4H9z',folder:'M3 7a2 2 0 0 1 2-2h4l2 2.5h8a2 2 0 0 1 2 2V18a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z',drive:'M3 13h18v6H3zM5.5 5h13L21 13H3zM17 16h.01',x:'M5 5l14 14M19 5L5 19',plus:'M12 5v14M5 12h14',right:'M9 5l7 7-7 7',left:'M15 5l-7 7 7 7',al:'M19 12H5M11 6l-6 6 6 6',ar:'M5 12h14M13 6l6 6-6 6',au:'M12 19V5M6 11l6-6 6 6',star:'M12 3.5l2.6 5.4 5.9.8-4.3 4.1 1 5.9-5.2-2.8-5.2 2.8 1-5.9L3.5 9.7l5.9-.8z',search:'M11 4a7 7 0 1 0 0 14 7 7 0 0 0 0-14zM20 20l-4-4',moon:'M20 14A8.5 8.5 0 0 1 10 4a8.5 8.5 0 1 0 10 10z',sun:'M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8zM12 2v2M12 20v2M2 12h2M20 12h2M5 5l1.4 1.4M17.6 17.6L19 19M19 5l-1.4 1.4M6.4 17.6L5 19',refresh:'M3 12a9 9 0 0 1 15-6.7L21 8M21 3v5h-5M21 12a9 9 0 0 1-15 6.7L3 16M3 21v-5h5',tree:'M4 4h5v4H4zM13 10h7v4h-7zM13 17h7v4h-7zM6.5 8v11H13M6.5 12H13',panel:'M3 4h18v16H3zM15 4v16',copy:'M9 9h11v11H9zM5 15H4V4h11v1',cut:'M6 15a3 3 0 1 0 0 6 3 3 0 0 0 0-6zM18 15a3 3 0 1 0 0 6 3 3 0 0 0 0-6zM8 16L17 3M16 16L7 3',paste:'M8 4H5v17h14V4h-3M8 2.5h8v4H8z',eyeoff:'M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12zM4 20L20 4',eye:'M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12zM12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6z',link:'M10 14a4 4 0 0 0 6 0l3-3a4 4 0 0 0-6-6l-1 1M14 10a4 4 0 0 0-6 0l-3 3a4 4 0 0 0 6 6l1-1',edit:'M4 20h4L20 8l-4-4L4 16z',trash:'M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13',sliders:'M4 7h10M18 7h2M4 17h2M10 17h10M16 5v4M8 15v4',grip:'M9 6h.01M15 6h.01M9 12h.01M15 12h.01M9 18h.01M15 18h.01',pause:'M8 5v14M16 5v14',play:'M7 4l12 8-12 8z',list:'M4 6h16M4 12h16M4 18h16',grid:'M4 4h7v7H4zM13 4h7v7h-7zM4 13h7v7H4zM13 13h7v7h-7z',kb:'M2 6h20v12H2zM6 10h.01M10 10h.01M14 10h.01M18 10h.01M8 14h8',more:'M5 12h.01M12 12h.01M19 12h.01',zoom:'M4 9V4h5M20 9V4h-5M4 15v5h5M20 15v5h-5',open:'M14 4h6v6M20 4l-9 9M18 14v6H4V6h6',app:'M4 4h16v16H4zM4 9h16',newf:'M3 7a2 2 0 0 1 2-2h4l2 2.5h8a2 2 0 0 1 2 2V18a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2zM12 11v6M9 14h6',check:'M5 12l5 5 9-11',
gear:'M12.22 2h-.44a2 2 0 0 0-2 2v.18a2 2 0 0 1-1 1.73l-.43.25a2 2 0 0 1-2 0l-.15-.08a2 2 0 0 0-2.73.73l-.22.38a2 2 0 0 0 .73 2.73l.15.1a2 2 0 0 1 1 1.72v.51a2 2 0 0 1-1 1.74l-.15.09a2 2 0 0 0-.73 2.73l.22.38a2 2 0 0 0 2.73.73l.15-.08a2 2 0 0 1 2 0l.43.25a2 2 0 0 1 1 1.73V20a2 2 0 0 0 2 2h.44a2 2 0 0 0 2-2v-.18a2 2 0 0 1 1-1.73l.43-.25a2 2 0 0 1 2 0l.15.08a2 2 0 0 0 2.73-.73l.22-.39a2 2 0 0 0-.73-2.73l-.15-.08a2 2 0 0 1-1-1.74v-.5a2 2 0 0 1 1-1.74l.15-.09a2 2 0 0 0 .73-2.73l-.22-.38a2 2 0 0 0-2.73-.73l-.15.08a2 2 0 0 1-2 0l-.43-.25a2 2 0 0 1-1-1.73V4a2 2 0 0 0-2-2zM12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6z'};
const ic=n=>`<svg class="i" viewBox="0 0 24 24" aria-hidden="true"><path d="${P[n]}"/></svg>`;
const calm=()=>matchMedia('(prefers-reduced-motion:reduce)').matches;

/* ---- đường dẫn: '' là This PC ---- */
const isRoot=p=>p.length<=3&&p[1]==':',low=p=>p.toLowerCase(),eq=(a,b)=>low(a)==low(b);
const norm=p=>{p=p.replace(/\//g,'\\');return isRoot(p)?p[0].toUpperCase()+':\\':p.replace(/\\+$/,'')};
const join=(p,n)=>p?p.endsWith('\\')?p+n:p+'\\'+n:n;
const up1=p=>{if(!p||isRoot(p))return'';const i=p.lastIndexOf('\\');if(p.startsWith('\\\\')&&p.split('\\').length<=4)return'';const r=p.slice(0,i);return r.length==2?r+'\\':r};
const chain=p=>{const a=[];for(;p;p=up1(p))a.unshift(p);a.unshift('');return a};
let drives=[];
/* ổ đĩa được ẩn: không hiện ở This PC, Tree và search mọi ổ (chỉ trong M Stack, ổ vẫn chạy bình thường) */
const offDrv=p=>(ui.noDrives||[]).some(x=>eq(x,p));
async function rDrives(){await loadKids('',1);if(!act)return;syncTree();if(query)search();else if(!act.path)load()}
function setDrv(a,hide){const o=(ui.noDrives||[]).filter(x=>!a.some(p=>eq(x,p)));keep('noDrives',hide?[...o,...a]:o,1);if(hide){sel.clear();paint()}rDrives();toast(hide?`Hidden: ${a.map(nameOf).join(', ')} · Right-click This PC to show it again`:`Showing ${a.map(nameOf).join(', ')}`)}
const hideItem=a=>[a.length>1?`Hide ${a.length} drives`:'Hide this drive','eyeoff',()=>setDrv(a,1)],showItems=()=>(ui.noDrives||[]).map(p=>['Show '+nameOf(p),'eye',()=>setDrv([p],0)]);
const nameOf=p=>!p?'This PC':isRoot(p)?drives.find(d=>eq(d.path,p))?.name||p.slice(0,2):p.slice(p.lastIndexOf('\\')+1);
const extOf=n=>{const i=n.lastIndexOf('.');return i>0?n.slice(i+1).toLowerCase():''};
const inside=(p,d)=>low(p)==low(d)||low(p).startsWith(low(d.endsWith('\\')?d:d+'\\'));

/* ---- trạng thái ---- */
let ui={},cfg={},ver='',act=null,tabs=[],uid=Date.now()%1e7,L=[],sel=new Set,anchor=null,focus=null,query='',px=128,cutSet=new Set,closed=[],jobs=[],inited=false,stats='';
const keep=(key,value,share)=>{ui[key]=value;call('ui',{key,value,share:!!share})};
const T=(path,x)=>({id:++uid,path,b:[],f:[],top:0,...x});
const pack=t=>({path:t.path,b:t.b.slice(-20),f:t.f.slice(-20),top:t.top});
let svT;const saveTabs=()=>{clearTimeout(svT);svT=setTimeout(()=>keep('tabs',{list:tabs.map(pack),on:tabs.indexOf(act)}),400)};
const MENU=[['with','Open with…','open',''],['tab','Open in new tab','plus',''],['quick','Quick view','eye','Space'],['copy','Copy','copy','Ctrl+C'],['cut','Cut (move)','cut','Ctrl+X'],['paste','Paste here','paste','Ctrl+V'],['rename','Rename','edit','F2'],['path','Copy path','link','Ctrl+Shift+C'],['zip','Compress to ZIP','zip','Ctrl+Shift+Z'],['rar','Compress to RAR','zip',''],['unzip','Extract','unzip','Ctrl+Shift+E'],['star','Add bookmark','star','Ctrl+D'],['newf','New folder','newf','Ctrl+Shift+N'],['del','Delete','trash','Del']];
let hasRar=false;
/* mục mới của app được chèn đúng chỗ của nó, kể cả khi menu đã được tùy biến */
const menuList=()=>{const o=(ui.menu||[]).filter(m=>m[2]||MENU.some(x=>x[0]==m[0]));MENU.forEach((m,i)=>{if(o.some(x=>x[0]==m[0]))return;const k=i?o.findIndex(x=>x[0]==MENU[i-1][0]):-1;o.splice(k<0?(i?o.length:0):k+1,0,[m[0],1])});return o.filter(m=>m[0]!='rar'||hasRar)};
const COLORS=['#E5383B','#F2B84B','#2EB872','#3D9BFF','#A77BDB','#FF8A3D','#22C3A6','#8D929C'];

/* ---- định dạng ---- */
const fsz=b=>b<1024?b+' B':b<1048576?Math.round(b/1024)+' KB':b<1073741824?(b/1048576).toFixed(b<1e7?1:0)+' MB':(b/1073741824).toFixed(b<1e11?1:0)+' GB';
const two=n=>String(n).padStart(2,'0'),fdt=t=>{if(!t)return'';const d=new Date(t);return`${two(d.getDate())}/${two(d.getMonth()+1)}/${d.getFullYear()} ${two(d.getHours())}:${two(d.getMinutes())}`};
const ty=f=>f.drv?'Drive':f.d?'Folder':(extOf(f.n)||'file').toUpperCase();
const hl=n=>{if(!query)return esc(n);let o='',i=0;const l=low(n),ts=low(query).split(/\s+/).filter(Boolean);while(i<n.length){let b=-1,w='';for(const t of ts){const k=l.indexOf(t,i);if(k>=0&&(b<0||k<b)){b=k;w=t}}if(b<0)break;o+=esc(n.slice(i,b))+'<mark>'+esc(n.slice(b,b+w.length))+'</mark>';i=b+w.length}return o+esc(n.slice(i))};

/* ---- thumbnail ---- */
const WEB=new Set('png jpg jpeg webp gif bmp svg avif ico jfif'.split(' ')),VID=new Set('mp4 webm m4v mov mkv'.split(' ')),AUD=new Set('mp3 wav ogg m4a flac aac'.split(' ')),
TXT=new Set('txt json atlas xml js ts md log csv ini cs html css yml yaml fnt plist py bat cmd ps1 sh lua glsl frag vert effect fire prefab anim meta cfg skel'.split(' ').filter(x=>x!='skel')),
TH=new Set([...WEB,...VID,...'psd psb pdf tif tiff heic heif avi wmv flv mpg mpeg ai eps cr2 nef arw dng raf orf exr tga dds hdr blend fbx obj glb gltf stl 3mf kra clip sai sai2 docx pptx xlsx doc ppt xls mp3 flac m4a epub cbz url'.split(' ')].filter(x=>x!='url'));
const noThumb=new Set;
const img=(k,p,s,v,n)=>`https://img.mstack/${k}?s=${s}${n?'&n='+n:''}&v=${v||0}&p=${encodeURIComponent(p)}`;
const drvUrl=(p,v)=>/^[a-z]:\\/i.test(p)?`https://${p[0].toLowerCase()}.drive.mstack/${p.slice(3).split('\\').map(encodeURIComponent).join('/')}?v=${v||0}`:null;
const bucket=()=>{const n=px*devicePixelRatio;return n<=32?32:n<=48?48:n<=96?96:n<=256?256:768};
const FB='<svg class="fb" viewBox="0 0 100 100"><path d="M8 24a6 6 0 0 1 6-6h24l9 10h39a6 6 0 0 1 6 6v46a6 6 0 0 1-6 6H14a6 6 0 0 1-6-6z" fill="#D9962B"/></svg>',FF='<svg viewBox="0 0 100 100"><path d="M8 48h84v32a6 6 0 0 1-6 6H14a6 6 0 0 1-6-6z" fill="#F6C14F"/><path d="M8 48h84v3H8z" fill="#FFE19A"/></svg>';
const FS='<svg viewBox="0 0 100 100"><path d="M8 24a6 6 0 0 1 6-6h24l9 10h39a6 6 0 0 1 6 6v46a6 6 0 0 1-6 6H14a6 6 0 0 1-6-6z" fill="#D9962B"/><path d="M8 38h84v42a6 6 0 0 1-6 6H14a6 6 0 0 1-6-6z" fill="#F6C14F"/><path d="M8 38h84v3H8z" fill="#FFE19A"/></svg>';
const DK='<svg viewBox="0 0 100 100"><path d="M20 30h60l12 30H8z" fill="#9DB0CC"/><rect x="8" y="58" width="84" height="22" rx="4" fill="#5E7396"/><circle cx="80" cy="69" r="4" fill="#5FE39A"/></svg>';
const icoTag=(f,s)=>`<img class="ico" alt="" data-p="${esc(f.p)}" data-k="i" src="${esc(img('i',f.p,Math.max(32,Math.min(256,s)),0))}">`;
function thumb(f,s){if(f.drv)return DK;if(f.d)return s>=96&&!noThumb.has(f.p)&&!query?FB+`<img class="peek" alt="" data-p="${esc(f.p)}" data-k="peek" src="${esc(img('peek',f.p,s>256?256:96,f.t))}">`+FF:FS;
 return TH.has(extOf(f.n))&&!noThumb.has(f.p)?`<img class="t" alt="" data-p="${esc(f.p)}" data-k="t" src="${esc(img('t',f.p,s,f.t))}">`:icoTag(f,s)}
function thumbFail(e){const i=e.target;if(i.tagName!='IMG'||!i.dataset.k)return;const p=i.dataset.p;if(i.dataset.k=='i')return i.remove();noThumb.add(p);if(i.dataset.k=='peek'){i.parentNode.innerHTML=FS}else{i.className='ico';i.dataset.k='i';i.src=img('i',p,Math.max(32,Math.min(256,bucket())),0)}}

/* ---- lưới ảo: chỉ dựng những ô đang nhìn thấy ---- */
const M=$('#main'),G=$('#grid');let geo={cols:1,w:0,h:32,gap:0,list:false},els=new Map,lastB=0;
addEventListener('error',thumbFail,true);
/* flow: danh sách nhỏ chỉ có icon và tên, xếp từ trên xuống rồi sang cột bên phải, cuộn ngang. Bật khi kéo thanh trượt hết về bên trái */
const FH=22,at=()=>geo.flow?M.scrollLeft:M.scrollTop,scrollTo1=v=>{wx=null;if(geo.flow)M.scrollLeft=v;else M.scrollTop=v};let wx=null,pen=null;
function flowGeo(){if(!pen){pen=document.createElement('canvas').getContext('2d');pen.font='13px '+getComputedStyle(document.body).fontFamily}
 const rows=Math.max(1,Math.floor((M.clientHeight-28)/FH)),top=Math.max(160,Math.min(600,M.clientWidth-28)),iw=L.map(f=>Math.min(top,Math.ceil(pen.measureText(f.n).width)+34)),X=[],C=[];let x=0;
 for(let i=0;i<iw.length;i+=rows){let w=0;for(let j=i;j<Math.min(i+rows,iw.length);j++)if(iw[j]>w)w=iw[j];X.push(x);C.push(w);x+=w+16}return{list:true,flow:true,cols:1,gap:0,h:FH,w:0,rows,iw,X,C,all:Math.max(0,x-16)}}
/* các mục nằm trong khung (toạ độ trong lưới): từ mục thứ a tới trước mục thứ b */
function span(l,t,r,b){if(geo.flow){const{X,C,rows}=geo;let a=0;while(a<X.length&&X[a]+C[a]<l)a++;let z=a;while(z<X.length&&X[z]<=r)z++;return[a*rows,Math.min(L.length,z*rows)]}const H=geo.h+geo.gap;return[Math.max(0,Math.floor(t/H))*geo.cols,Math.min(L.length,(Math.floor(b/H)+1)*geo.cols)]}
function layout(){const list=px<48,flow=px<=16,o=geo;M.classList.toggle('flow',flow);$('#cols').hidden=!list||flow;const W=M.clientWidth-28;if(flow)geo=flowGeo();else if(list)geo={list,cols:1,gap:0,w:W,h:Math.max(28,px+10)};else{const gap=8,min=Math.max(px+24,84),cols=Math.max(1,Math.floor((W+gap)/(min+gap)));geo={list,cols,gap,w:(W-(cols-1)*gap)/cols,h:px+16+6+36+(query?16:0)+(!act?.path&&!query?28:0)}}
 const b=bucket();if(o.list!=list||!o.flow!=!flow||b!=lastB)wipe();lastB=b;G.classList.toggle('list',list);G.classList.toggle('flow',flow);G.style.setProperty('--s',px+'px');
 const rows=Math.ceil(L.length/geo.cols);G.style.width=flow&&L.length?geo.all+'px':'';G.style.height=L.length?flow?geo.rows*FH+'px':rows*(geo.h+geo.gap)-geo.gap+'px':'';for(const[p,e]of els)place(e,e._i);draw()}
const wipe=()=>{for(const e of els.values())e.remove();els.clear()};
const pos=i=>geo.flow?{x:geo.X[Math.floor(i/geo.rows)],y:i%geo.rows*FH}:({x:(i%geo.cols)*(geo.w+geo.gap),y:Math.floor(i/geo.cols)*(geo.h+geo.gap)});
function place(e,i){const q=pos(i);e._i=i;e.style.cssText=`left:${q.x}px;top:${q.y}px;width:${geo.flow?geo.iw[i]:geo.w}px;height:${geo.h}px`}
function cellHtml(f){const s=bucket(),x=extOf(f.n),cap=f.drv&&f.total?`<div class="pt">${fsz(f.free)} free of ${fsz(f.total)}</div><div class="cap${f.free/f.total<.08?' full':''}"><i style="width:${100-f.free/f.total*100}%"></i></div>`:'';
 return`<div class="th">${thumb(f,s)}${!f.d&&['psd','psb','pdf','mp4','mov','mkv','webm','gif','avi'].includes(x)&&px>=64?`<span class="badge">${x.toUpperCase()}</span>`:''}</div><div class="nm"><span class="tx">${hl(f.n)}</span>${geo.list&&!geo.flow&&query?`<span class="pt">${esc(up1(f.p))}</span>`:''}</div>${!geo.list&&query?`<div class="pt el">${esc(up1(f.p))}</div>`:''}${cap}<div class="c ty el">${ty(f)}</div><div class="c s">${f.drv?fsz(f.total):f.d||f.s==null?'':fsz(f.s)}</div><div class="c dt">${fdt(f.t)}</div>`}
const cls=f=>'it'+(sel.has(f.p)?' sel':'')+(cutSet.has(low(f.p))?' cut':'')+(f.h?' hid':'');
function draw(){if(!L.length){wipe();return}const[a,b]=span(M.scrollLeft-314,M.scrollTop-314,M.scrollLeft+M.clientWidth+300,M.scrollTop+M.clientHeight+300);
 const want=new Set;for(let i=a;i<b;i++)want.add(L[i].p);for(const[p,e]of els)if(!want.has(p)){e.remove();els.delete(p)}
 const fr=document.createDocumentFragment(),need=[];for(let i=a;i<b;i++){const f=L[i];let e=els.get(f.p);if(e&&e._f!==f&&(e._f.t!=f.t||e._f.s!=f.s||e._q!=query)){e.remove();els.delete(f.p);e=null}if(!e){e=document.createElement('div');e.innerHTML=cellHtml(f);e._q=query;els.set(f.p,e);fr.append(e)}e._f=f;e.className=cls(f);place(e,i);if(f.s===undefined&&!f.drv)need.push(f)}
 G.append(fr);if(need.length)askStat(need)}
let stT;function askStat(a){clearTimeout(stT);stT=setTimeout(async()=>{const r=await call('stat',{paths:a.map(f=>f.p)});const gone=new Set(a.filter((f,i)=>!r[i]||query&&(r[i][3]==2||r[i][3]&&!ui.hidden)));if(gone.size&&query){L=L.filter(f=>!gone.has(f));layout()}a.forEach((f,i)=>{const x=r[i];if(!x){f.s=null;return}f.s=x[0]?null:x[1];f.t=x[2];f.h=x[3];const e=els.get(f.p);if(e){e.className=cls(f);const S=e.querySelector('.s'),D=e.querySelector('.dt');if(S)S.textContent=f.s==null?'':fsz(f.s);if(D)D.textContent=fdt(f.t)}});if(sel.size==1)metaOnly()},60)}
/* ---- rê chuột vào file: kích thước ảnh, ngày sửa, dung lượng ---- */
const DIM=new Set('png jpg jpeg jfif webp gif bmp ico avif heic heif tif tiff psd psb tga dng cr2 nef arw'.split(' ')),dims=new Map;let tip=null,tipT=0,tipF=null;
function noTip(){clearTimeout(tipT);tipF=null;tip?.remove();tip=null}
async function showTip(f,x,y){if(mn||full||renaming||$('.ov'))return;const k=f.p+'|'+f.t,im=!f.d&&DIM.has(extOf(f.n));if(im&&!dims.has(k)){const d=await call('dim',{path:f.p}).catch(()=>null);if(dims.size>5000)dims.clear();dims.set(k,d)}if(tipF!=f||renaming)return;
 const d=im&&dims.get(k),r=[d&&['Dimensions',d[0]+' × '+d[1]],f.t&&['Modified',fdt(f.t)],!f.d&&f.s!=null&&['Size',fsz(f.s)],geo.flow&&query&&['Location',esc(up1(f.p))]].filter(Boolean);if(!r.length)return;
 tip=document.createElement('div');tip.className='tip';tip.innerHTML=`${r.map(a=>`<div><span>${a[0]}</span>${a[1]}</div>`).join('')}`;document.body.append(tip);
 const w=tip.offsetWidth,h=tip.offsetHeight;tip.style.left=Math.max(6,Math.min(x+14,innerWidth-w-6))+'px';tip.style.top=(y+20+h>innerHeight-6?Math.max(6,y-h-10):y+20)+'px'}
G.addEventListener('pointermove',e=>{const f=e.target.closest?.('.it')?._f;if(!f||f.drv||e.buttons)return noTip();if(tipF==f&&tip)return;if(tipF!=f)noTip();tipF=f;clearTimeout(tipT);const x=e.clientX,y=e.clientY;tipT=setTimeout(()=>showTip(f,x,y),400)});
G.addEventListener('pointerleave',noTip);for(const t of['pointerdown','keydown','wheel','blur','dragover'])addEventListener(t,noTip,{capture:true,passive:true});
let raf=0;M.addEventListener('scroll',()=>{if(!raf)raf=requestAnimationFrame(()=>{raf=0;draw()})},{passive:true});
let rsz=0;new ResizeObserver(()=>{if(inited&&!rsz)rsz=requestAnimationFrame(()=>{rsz=0;layout()})}).observe(M);
const coll=new Intl.Collator('vi',{numeric:true,sensitivity:'base'});
function sortL(a){const{k='n',d=1}=ui.sort||{},c={n:(x,y)=>coll.compare(x.n,y.n),t:(x,y)=>(x.t-y.t)||coll.compare(x.n,y.n),s:(x,y)=>((x.s||0)-(y.s||0))||coll.compare(x.n,y.n),e:(x,y)=>coll.compare(extOf(x.n),extOf(y.n))||coll.compare(x.n,y.n)}[k];if(a[0]?.drv)return a.sort((x,y)=>coll.compare(x.p,y.p));return a.sort((x,y)=>(y.d-x.d)||c(x,y)*d)}
const SN={n:'Name',t:'Modified',s:'Size',e:'Type'};
function rSort(){const{k='n',d=1}=ui.sort||{};$('#srt').textContent=SN[k]+(d>0?' ↑':' ↓');$('#cols').innerHTML=['n','e','s','t'].map(x=>`<button data-k="${x}" class="${x==k?'on ':''}${x=='e'?'ty':''}">${SN[x]}${x==k?d>0?' ↑':' ↓':''}</button>`).join('')}
function setSort(k){const o=ui.sort||{k:'n',d:1};keep('sort',{k,d:o.k==k?-o.d:k=='n'||k=='e'?1:-1},1);rSort();if(!query){sortL(L);layout()}}
$('#cols').onclick=e=>{const b=e.target.closest('button');if(b)setSort(b.dataset.k)};
$('#srt').onclick=e=>{const r=e.currentTarget.getBoundingClientRect();popMenu(r.left,r.top-150,Object.entries(SN).map(([k,n])=>[n,(ui.sort?.k||'n')==k?'check':'list',()=>setSort(k)]))};

/* ---- đọc thư mục ---- */
let seq=0;
const drvItems=()=>drives.filter(d=>!offDrv(d.path)).map(d=>({p:d.path,n:d.name,d:1,drv:1,t:0,s:null,total:d.total,free:d.free}));
async function load(fresh){if(query)return search();const t=act,my=++seq,path=t.path;if(fresh){const c=t.cache;if(c){L=sortL(c);show(t.top)}else M.classList.add('busy')}
 let a;try{if(!path){drives=await call('drives');a=drvItems()}else a=(await call('list',{path,hidden:!!ui.hidden})).map(r=>({p:join(path,r[0]),n:r[0],d:r[1],s:r[2],t:r[3],h:r[4]}))}
 catch(e){if(my!=seq)return;M.classList.remove('busy');if(!fresh&&path){const s=await call('stat',{paths:[path]});if(my!=seq)return;if(!s[0]){go(up1(path),{hist:0});act.lost={from:path,to:act.path};return}}wipe();L=[];G.style.height=G.style.width='';G.innerHTML=`<div class="empty"><h2>Couldn't open this</h2>${esc(e.message)}<br><button class="btn" id="retry">Try again</button></div>`;$('#retry').onclick=()=>load(1);foot();return}
 if(my!=seq)return;M.classList.remove('busy');t.cache=a;L=sortL(a);if(!fresh){const have=new Set(L.map(f=>f.p));for(const p of sel)if(!have.has(p))sel.delete(p)}show(fresh&&!t.shown?t.top:null);t.shown=1;if(path)call('watch',{path});else call('watch',{path:''})}
function show(top){G.querySelector('.empty')?.remove();if(!L.length){wipe();G.style.height='';G.innerHTML=`<div class="empty"><h2>${query?inHere()?'Nothing in '+esc(nameOf(act.path)):'Nothing found':'This folder is empty'}</h2>${query?'Try a shorter or different name':'Drag files here, or copy them elsewhere and press Ctrl+V'}${query&&inHere()?'<br><button class="btn" id="sa">Search all drives</button>':''}</div>`;const a=$('#sa');if(a)a.onclick=()=>setScope('all')}layout();if(top!=null){scrollTo1(top);draw()}foot()}
function foot(){let s=0;if(sel.size)for(const f of L)if(sel.has(f.p))s+=f.s||0;$('#cnt').textContent=(query?stats:items(L.length))+(sel.size?` · ${sel.size} selected${s?' ('+fsz(s)+')':''}`:'')}
/* phạm vi tìm: thư mục đang mở (kèm thư mục con) hoặc mọi ổ. Ở This PC thì luôn là mọi ổ */
const inHere=()=>!!act?.path&&ui.scope!='all';
function rScope(){const h=inHere(),b=$('#sc');$('#q').placeholder=h?'Search '+nameOf(act.path):'Search all drives';b.hidden=!act?.path;b.innerHTML=ic(h?'folder':'drive')+`<span>${h?'This folder':'All drives'}</span>`;b.title=h?'Searching this folder and its subfolders. Click to search all drives':'Searching all drives. Click to search only this folder';b.setAttribute('aria-label',b.title)}
function setScope(s){if((ui.scope||'here')!=s){keep('scope',s,1);rScope();if(query)search()}$('#q').focus()}
$('#sc').onclick=()=>setScope(inHere()?'all':'here');
let qT;async function search(){const q=query,my=++seq;const here=inHere();let r;const slow=setTimeout(()=>{if(my==seq)$('#cnt').textContent='Searching '+nameOf(act.path)+'…'},250);try{r=await call('search',{q,under:act.path,only:here,hidden:!!ui.hidden,noDrives:ui.noDrives||[]})}catch(e){return toast(e.message)}finally{clearTimeout(slow)}if(!r||my!=seq||q!=query)return;L=r.hits.map(h=>({p:h[0],n:nameOf(h[0]),d:h[1]}));
 stats=`${r.total.toLocaleString('en')} ${r.total==1?'result':'results'} ${here?'in '+nameOf(act.path):'on all drives'} · ${r.ms<1?'<1':Math.round(r.ms)} ms`+(r.state!='ready'?' · still indexing drives, results may be incomplete':'');show(0)}
$('#q').oninput=e=>{query=e.target.value.trim();sel.clear();rQuick();clearTimeout(qT);if(!query){act.shown=0;load(1);return}qT=setTimeout(search,30)};
function clearQ(){if(!query&&!$('#q').value)return;query='';$('#q').value='';wipe()}

/* ---- điều hướng ---- */
function go(p,{hist=1,pick}={}){p=norm(p);if(hist&&p!=act.path){act.b.push(act.path);act.f=[]}act.top=0;act.lost=null;if(p!=act.path){act.cache=null;act.shown=0}act.path=p;treeP='';sel.clear();anchor=focus=pick||null;if(pick)sel.add(pick);clearQ();chrome2();load(1).then(()=>{if(pick)reveal(pick)});saveTabs()}
function chrome2(){rTabs();rNav();syncTree();rQuick()}
function pickTab(t){if(act&&act!=t)act.top=at();act=t;treeP='';t.shown=0;sel.clear();anchor=focus=null;clearQ();wipe();chrome2();load(1);saveTabs()}
const back=(a,b)=>{if(a.length){b.push(act.path);go(a.pop(),{hist:0})}};
function addTab(p,x,at){const t=T(norm(p),x);tabs.splice(at??tabs.indexOf(act)+1,0,t);pickTab(t);return t}
function closeTab(t){if(tabs.length<2){saveNow();return call('win',{act:'close'})}const i=tabs.indexOf(t);closed.push(pack(t));tabs.splice(i,1);if(act==t){act=null;pickTab(tabs[Math.min(i,tabs.length-1)])}else{rTabs();saveTabs()}}
const saveNow=()=>{clearTimeout(svT);if(act)act.top=at();keep('tabs',{list:tabs.map(pack),on:tabs.indexOf(act)})};
function reveal(p){const i=L.findIndex(f=>f.p==p);if(i<0)return;const q=pos(i),y=q.y+14;wx=null;if(geo.flow){const x=q.x+14,w=geo.iw[i];if(x<M.scrollLeft||w>M.clientWidth-28)M.scrollLeft=x-14;else if(x+w>M.scrollLeft+M.clientWidth)M.scrollLeft=x+w-M.clientWidth+14}else if(y<M.scrollTop)M.scrollTop=y-14;else if(y+geo.h>M.scrollTop+M.clientHeight)M.scrollTop=y+geo.h-M.clientHeight+14;draw()}
async function openPath(p){p=norm(p.trim().replace(/^"|"$/g,''));if(!p)return go('');const[s]=await call('stat',{paths:[p]});if(!s)return toast('Not found: '+p);s[0]?go(p):go(up1(p),{pick:p})}
async function openIt(f){if(f.d)return go(f.p);try{const d=await call('open',{path:f.p});if(d)go(d)}catch(e){toast(e.message)}}

/* ---- tab + thanh địa chỉ + bookmark ---- */
const tabHtml=t=>`<div class="tab${t==act?' on':''}" data-t="${t.id}" title="${esc(t.path||'This PC')}">${ic(!t.path||isRoot(t.path)?'drive':'folder')}<span class="el">${esc(nameOf(t.path))}</span><button class="x" title="Close tab (Ctrl+W)" aria-label="Close tab">${ic('x')}</button></div>`;
function rTabs(){$('#tabs').innerHTML=tabs.map(tabHtml).join('');stripRect()}
const stripRect=()=>{const r=$('#strip').getBoundingClientRect();$('#tabs').classList.toggle('slim',r.width/tabs.length<62);call('strip',{x:r.x,y:r.y,w:r.width,h:r.height})};
addEventListener('resize',stripRect);
function rNav(){rScope();$('#addr').innerHTML=chain(act.path).map((p,i)=>(i?ic('right'):'')+`<button class="el" data-p="${esc(p)}">${esc(nameOf(p))}</button>`).join('');fitAddr();$('#bk').disabled=!act.b.length;$('#fwd').disabled=!act.f.length;$('#up').disabled=!act.path;$('#star').classList.toggle('on',(ui.marks||[]).some(m=>eq(m.p,act.path)))}
/* hẹp quá thì giấu bớt các cấp ở giữa, luôn giữ thư mục đang mở */
function fitAddr(){const a=$('#addr'),k=[...a.children];if(!k.length||k[0].tagName=='INPUT')return;k.forEach(e=>{e.hidden=false;e.style.display='';e.style.flexShrink=0});for(let i=2;a.scrollWidth>a.clientWidth&&i<k.length-1;i+=2)k[i].style.display=k[i-1].style.display='none';if(a.scrollWidth>a.clientWidth&&k.length>1)k[0].style.display='none';k[k.length-1].style.flexShrink=1}
addEventListener('resize',()=>act&&fitAddr());
function editAddr(){const a=$('#addr');a.innerHTML='<input spellcheck="false" aria-label="Path">';const i=a.firstChild;i.value=act.path;i.focus();i.select();let d=0;const end=()=>{if(!d){d=1;rNav()}};i.onblur=end;i.onkeydown=e=>{e.stopPropagation();if(e.key=='Enter'){const v=i.value;end();openPath(v);M.focus()}if(e.key=='Escape'){end();M.focus()}}}
$('#addr').onclick=e=>{const b=e.target.closest('button');if(b)go(b.dataset.p);else if(e.target.tagName!='INPUT')editAddr()};
function rMarks(){$('#marks').innerHTML=(ui.marks||[]).map((m,i)=>`<button class="mark${m.file?' file':''}" data-i="${i}" style="--c:${esc(m.c)}" title="${esc(m.p)}"><i></i><span class="el">${esc(m.n)}</span></button>`).join('')||'<span style="color:var(--muted)">Click the star or press Ctrl+D to bookmark folders you use often</span>';if(act)rNav()}
const setMarks=a=>{keep('marks',a,1);rMarks()};
function star(p,file){if(!p)return toast('Open a folder before adding a bookmark');const a=(ui.marks||[]).slice(),i=a.findIndex(m=>eq(m.p,p));if(i>=0){a.splice(i,1);toast('Bookmark removed')}else a.push({p,n:nameOf(p),c:COLORS[a.length%5],file:file?1:0});setMarks(a)}
const B=$('#marks');
B.onclick=e=>{const b=e.target.closest('.mark');if(!b||B._d)return;const m=ui.marks[b.dataset.i];m.file?openIt({p:m.p}):openPath(m.p)};
B.onauxclick=e=>{const b=e.target.closest('.mark');if(e.button==1&&b&&!ui.marks[b.dataset.i].file)addTab(ui.marks[b.dataset.i].p)};
B.oncontextmenu=e=>{e.preventDefault();const b=e.target.closest('.mark');if(!b)return;const i=+b.dataset.i,a=ui.marks.map(m=>({...m})),m=a[i];popMenu(e.clientX,e.clientY,[...m.file?[]:[['Open in new tab','plus',()=>addTab(m.p)]],['Rename bookmark','edit',async()=>{const n=await ask('Rename bookmark','',m.n);if(n){m.n=n;setMarks(a)}}],['Remove bookmark','trash',()=>{a.splice(i,1);setMarks(a)}],0,{dots:COLORS,fn:c=>{m.c=c;setMarks(a)}}])};
B.addEventListener('wheel',e=>{B.scrollLeft+=e.deltaY},{passive:true});
dragSort(B,'.mark','x',()=>setMarks([...B.querySelectorAll('.mark')].map(n=>ui.marks[n.dataset.i])));
$('#star').onclick=()=>star(act.path);$('#bk').onclick=()=>back(act.b,act.f);$('#fwd').onclick=()=>back(act.f,act.b);$('#up').onclick=()=>act.path&&go(up1(act.path),{pick:act.path});$('#newtab').onclick=()=>addTab('');

/* ---- Tree, đồng bộ 2 chiều ---- */
const TR=$('#tree'),kids=new Map,open=new Set(['']);let trS=0;
/* thư mục vừa bấm bên Tree: Del sẽ xóa nó, miễn là chưa chọn gì ở khung giữa */
let treeP='';
async function loadKids(p,force){if(!force&&kids.has(low(p)))return;let a;if(!p){if(!drives.length)drives=await call('drives');a=drives.filter(d=>!offDrv(d.path)).map(d=>[d.path,1])}else try{a=(await call('dirs',{path:p,hidden:!!ui.hidden})).map(r=>[join(p,r[0]),r[1]]).sort((x,y)=>coll.compare(x[0],y[0]))}catch{a=[]}kids.set(low(p),a)}
let tRn=0;/* đang gõ tên mới trong Tree: không vẽ lại, kẻo mất ô gõ */
function rTree(){if(tRn)return;const o=[],row=(p,d,has)=>{const op=open.has(low(p))&&kids.has(low(p));o.push(`<div class="tn${eq(p,act?.path??'-')?' on':''}${!p||isRoot(p)?' drv':''}" data-p="${esc(p)}" title="${esc(p||'This PC')}" style="padding-left:${d*13}px">${has?`<button class="tw${op?' open':''}" tabindex="-1" aria-label="Bung / thu">${ic('right')}</button>`:'<span class="tw"></span>'}${ic(!p||isRoot(p)?'drive':'folder')}<span class="el">${esc(nameOf(p))}</span></div>`);if(op)for(const[k,h]of kids.get(low(p)))row(k,d+1,h)};row('',0,1);const y=TR.scrollTop;TR.innerHTML=o.join('');TR.scrollTop=y}
/* thư mục con của dir vừa thêm / bớt / đổi tên: nạp lại nhánh đó và mũi tên bung của nó */
async function freshTree(dir){if(!dir)return;await loadKids(dir,1);const e=kids.get(low(up1(dir)))?.find(e=>eq(e[0],dir));if(e&&!isRoot(dir))e[1]=kids.get(low(dir)).length?1:0;rTree()}
async function syncTree(){const my=++trS,p=act.path,c=chain(p);rTree();for(const a of c.slice(0,-1)){open.add(low(a));await loadKids(a);if(my!=trS)return}rTree();if(!tRn)TR.querySelector('.on')?.scrollIntoView({block:'nearest'})}
function renameTree(p){const el=[...TR.querySelectorAll('.tn')].find(e=>eq(e.dataset.p,p))?.querySelector('.el');if(!el||isRoot(p))return;free();renaming=tRn=1;const n=nameOf(p);el.innerHTML='<input id="rn" spellcheck="false">';const i=el.firstChild;i.value=n;i.focus();i.select();let d=0;
 const ok=s=>{if(d)return;d=1;renaming=tRn=0;const v=i.value.trim(),go=s&&v&&v!=n;el.textContent=go?v:n;M.focus({preventScroll:true});if(go)saveTree(p,v);else{syncTree();load()}};
 i.onblur=()=>ok(1);i.onkeydown=e=>{e.stopPropagation();if(e.key=='Enter')ok(1);if(e.key=='Escape')ok(0)}}
/* đổi xong thì phần C# báo on.fs cho mọi cửa sổ: tab, bookmark, Tree và danh sách tự đi theo */
async function saveTree(p,v){const was=treeP;saving++;try{await call('rename',{path:p,name:v,tell:true});if(eq(was,p))treeP=join(up1(p),v)}catch(e){if(e.locked)lockBox([p],e.locked,'renamed',()=>saveTree(p,v));else toast(e.message);rTree();load()}finally{saving--}}
TR.onclick=async e=>{const el=e.target.closest('.tn');if(!el||e.target.id=='rn')return;const p=el.dataset.p;if(e.detail==1&&p&&!isRoot(p)&&treeP&&eq(treeP,p)&&eq(p,act.path)&&e.target.closest('.el'))slowRn(()=>{if(!sel.size&&eq(treeP,p))renameTree(p)});if(e.target.closest('button.tw')){const k=low(p);if(open.has(k))open.delete(k);else{open.add(k);await loadKids(p,1)}return rTree()}if(!eq(p,act.path))go(p);else{sel.clear();paint();open.add(low(p));loadKids(p).then(rTree)}treeP=p};
TR.ondblclick=e=>{const el=e.target.closest('.tn');if(el&&e.target.id!='rn'&&!e.target.closest('button'))el.querySelector('button.tw')?.click()};
TR.onauxclick=e=>{const el=e.target.closest('.tn');if(e.button==1&&el)addTab(el.dataset.p)};
TR.oncontextmenu=e=>{if(e.target.id=='rn')return;e.preventDefault();const el=e.target.closest('.tn');if(!el)return;const p=el.dataset.p;if(!p){const a=showItems();return a.length?popMenu(e.clientX,e.clientY,a):0}popMenu(e.clientX,e.clientY,[['Open in new tab','plus',()=>addTab(p)],['Paste here','paste',()=>paste(p)],['Copy path','link',()=>copyText(p)],['Add bookmark','star',()=>star(p)],...isRoot(p)?[hideItem([p])]:[['Rename','edit',()=>renameTree(p),'F2'],['Delete','trash',()=>del(0,[p]),'Del']],0,['Windows menu…','more',()=>tell('shellMenu',{paths:[p],dir:up1(p)||p})],propItem([p])])};

/* ---- Quick view ---- */
let qS=0;
const fileOf=p=>L.find(f=>f.p==p),cur1=()=>focus&&sel.has(focus)?fileOf(focus):fileOf([...sel].pop());
async function viewer(box,f,big){const my=++box._n||(box._n=1);let z=1,x=0,y=0,pg=1,N=0;const e=extOf(f.n),W=s=>{box.innerHTML=s};
 if(f.d)return W(`<div class="cv plain"><div class="big">${f.drv?DK:FS}</div></div>`);
 if(VID.has(e)&&drvUrl(f.p))return W(`<div class="cv plain"><video controls ${big?'autoplay':''} src="${esc(drvUrl(f.p,f.t))}"></video></div>`);
 if(AUD.has(e)&&drvUrl(f.p))return W(`<div class="cv plain"><audio controls ${big?'autoplay':''} src="${esc(drvUrl(f.p,f.t))}"></audio></div>`);
 if(TXT.has(e)){let t;try{t=await call('text',{path:f.p})}catch(x){t=x.message}if(box._n!=my)return;W('<div class="cv plain"><pre></pre></div>');box.querySelector('pre').textContent=t;return}
 if(e=='pdf'){try{N=await call('pdf',{path:f.p})}catch{N=0}if(box._n!=my)return;if(!N)return W(`<div class="cv plain"><div class="empty">Couldn't read this PDF</div></div>`)}
 const own=WEB.has(e)&&drvUrl(f.p),real=own||N||e=='psd'||e=='psb'||TH.has(e);if(!real)return W(`<div class="cv plain"><div class="big th">${icoTag(f,256)}</div></div>`);
 W(`<div class="cv"><img alt=""></div><div class="vb">${N?`<button class="ib" data-a="p" title="Previous page (PageUp)">${ic('left')}</button><span class="pg"></span><button class="ib" data-a="n" title="Next page (PageDown)">${ic('right')}</button>`:''}<button class="ib" data-a="-" title="Zoom out"><b>−</b></button><span class="zz"></span><button class="ib" data-a="+" title="Zoom in"><b>+</b></button><button class="ib" data-a="0" title="Fit to view">${ic('zoom')}</button></div>`);
 const cv=box.querySelector('.cv'),im=cv.querySelector('img');let rw=0;
 const src=()=>{if(N){const w=Math.min(3600,Math.ceil(cv.clientWidth*devicePixelRatio*Math.max(1,z)/600)*600);if(w>rw){rw=w;im.src=img('pdf',f.p,w,f.t,pg)}}else im.src=own?drvUrl(f.p,f.t):e=='psd'||e=='psb'?img('psd',f.p,4096,f.t):img('t',f.p,1024,f.t)};
 im.onerror=()=>{if(!im.dataset.f){im.dataset.f=1;im.src=img('t',f.p,1024,f.t)}else if(im.dataset.f==1){im.dataset.f=2;im.className='small';im.src=img('i',f.p,256,0)}};
 const upd=()=>{im.style.transform=`translate(${x}px,${y}px) scale(${z})`;im.style.imageRendering=z>4?'pixelated':'';box.querySelector('.zz').textContent=Math.round(z*100)+'%';if(N)box.querySelector('.pg').textContent=pg+' / '+N};
 const zoom=(k,cx=0,cy=0)=>{const n=Math.min(16,Math.max(.2,z*k)),r=n/z;x=cx-(cx-x)*r;y=cy-(cy-y)*r;z=n;if(z<=1)x=y=0;upd();if(N)src()},fit=()=>{z=1;x=y=0;upd()};
 const turn=d=>{const n=Math.min(N,Math.max(1,pg+d));if(n!=pg){pg=n;rw=0;fit();src()}};box._turn=N?turn:null;
 cv.onwheel=w=>{w.preventDefault();if(N&&!w.ctrlKey&&z<=1)return turn(w.deltaY>0?1:-1);const r=cv.getBoundingClientRect();zoom(w.deltaY<0?1.15:.87,w.clientX-r.left-r.width/2,w.clientY-r.top-r.height/2)};cv.ondblclick=fit;
 cv.onpointerdown=d=>{if(d.button)return;cv.setPointerCapture(d.pointerId);const a=d.clientX-x,b=d.clientY-y;cv.onpointermove=m=>{x=m.clientX-a;y=m.clientY-b;upd()};cv.onpointerup=cv.onpointercancel=()=>cv.onpointermove=null};
 box.querySelector('.vb').onclick=c=>{const a=c.target.closest('button')?.dataset.a;if(a=='+')zoom(1.25);else if(a=='-')zoom(.8);else if(a=='0')fit();else if(a)turn(a=='n'?1:-1)};src();upd()}
let qkT;function rQuick(){clearTimeout(qkT);if($('#quick').hidden)return;const f=cur1();if(!f){qS=0;$('#quick').innerHTML=`<div class="empty"><h2>Quick view</h2>Select a file to preview it.<br>Press Space for a larger view.</div>`;return}
 qkT=setTimeout(()=>{const k=f.p+f.t;if(qS===k&&$('#quick .vw'))return metaOnly();qS=k;$('#quick').innerHTML='<div class="vw"></div><div class="meta"></div>';viewer($('#quick .vw'),f);metaOnly()},70)}
function metaOnly(){const f=cur1(),m=$('#quick .meta');if(!f||!m)return;m.innerHTML=`<h3>${esc(f.n)}</h3><div>Type<b>${ty(f)}</b></div>${f.drv?`<div>Free space<b>${fsz(f.free)} of ${fsz(f.total)}</b></div>`:f.d||f.s==null?'':`<div>Size<b>${fsz(f.s)}</b></div>`}<div class="dim" hidden>Dimensions<b></b></div>${f.t?`<div>Modified<b>${fdt(f.t)}</b></div>`:''}${up1(f.p)?`<div>Location<b class="el" title="${esc(up1(f.p))}">${esc(up1(f.p))}</b></div>`:''}`;
 const i=$('#quick .cv>img'),e=extOf(f.n);if(i&&WEB.has(e)&&e!='svg'){const s=()=>{if(i.naturalWidth&&!i.dataset.f){const d=m.querySelector('.dim');if(d){d.hidden=false;d.lastChild.textContent=i.naturalWidth+' × '+i.naturalHeight}}};i.complete?s():i.addEventListener('load',s,{once:true})}}
/* nhả file đang xem (video…) trước khi xóa / đổi tên / move */
const free=()=>{document.querySelectorAll('video,audio').forEach(v=>{v.pause();v.removeAttribute('src');v.load()});qS=0};
let full=null;
function showFull(){const f=cur1();if(!f)return;if(!full){full=document.createElement('div');full.className='full';document.body.append(full);full.onclick=e=>{if(e.target==full||e.target.closest('.cl'))shut()}}
 full.innerHTML=`<div><header><b class="el">${esc(f.n)}</b><button class="ib" data-o title="Open in its app (Enter)">${ic('open')}</button><button class="ib" data-s="-1" title="Previous file (←)">${ic('left')}</button><button class="ib" data-s="1" title="Next file (→)">${ic('right')}</button><button class="ib cl" title="Close (Esc)">${ic('x')}</button></header><div class="vw"></div></div>`;viewer(full.querySelector('.vw'),f,1);full.querySelectorAll('[data-s]').forEach(b=>b.onclick=()=>step(+b.dataset.s));full.querySelector('[data-o]').onclick=()=>openIt(f)}
const shut=()=>{full?.remove();full=null;M.focus()};

/* ---- chọn file ---- */
function paint(){if(sel.size)treeP='';for(const e of els.values())e.className=cls(e._f);foot();rQuick()}
function range(a,b){const i=L.findIndex(f=>f.p==a),j=L.findIndex(f=>f.p==b);if(i<0||j<0)return[b];return L.slice(Math.min(i,j),Math.max(i,j)+1).map(f=>f.p)}
function pick(f,e){if(e.shiftKey&&anchor)sel=new Set(range(anchor,f.p));else if(e.ctrlKey){sel.has(f.p)?sel.delete(f.p):sel.add(f.p);anchor=f.p}else{sel=new Set([f.p]);anchor=f.p}focus=f.p;paint()}
function step(d,ext){if(!L.length)return;let i=L.findIndex(f=>f.p==focus);i=i<0?0:Math.max(0,Math.min(L.length-1,i+d));const f=L[i];if(ext&&anchor)sel=new Set(range(anchor,f.p));else{sel=new Set([f.p]);anchor=f.p}focus=f.p;reveal(f.p);paint();if(full)showFull()}
const fileAt=e=>{const el=e.target.closest?.('.it');return el&&el._f};
let outDrag=null;
/* bấm vào tên của mục đang chọn, không bấm tiếp trong nửa giây: đổi tên. Bấm đúp, kéo, gõ phím, cuộn… thì thôi. Cú bấm để đưa cửa sổ lên trước không tính */
let slowT=0,focT=-1e3;const noSlow=()=>clearTimeout(slowT);for(const k of['pointerdown','dblclick','keydown','wheel'])addEventListener(k,noSlow,true);addEventListener('blur',noSlow);addEventListener('focus',()=>focT=performance.now());
function slowRn(fn){if(performance.now()-focT<400)return;noSlow();const t=act,at=act.path;slowT=setTimeout(()=>{if(act==t&&act.path==at&&!renaming&&!full&&!mn&&!$('.ov'))fn()},500)}
M.onpointerdown=e=>{treeP='';wx=null;if(e.button||e.target.id=='rn'||e.target.closest('.btn'))return;M.focus({preventScroll:true});const f=fileAt(e),r=M.getBoundingClientRect();if(!f&&(e.clientX>r.left+M.clientWidth||e.clientY>r.top+M.clientHeight))return;const sx=e.clientX,sy=e.clientY;
 if(f){const was=sel.has(f.p)&&!e.ctrlKey&&!e.shiftKey,nm=was&&sel.size==1&&!f.drv&&e.target.closest('.nm .tx');if(!was)pick(f,e);let out=0;track(m=>{if(out||Math.hypot(m.clientX-sx,m.clientY-sy)<7||!sel.has(f.p)||f.drv)return;out=1;tell('dragOut',{paths:[f.p,...[...sel].filter(p=>p!=f.p)]})},()=>{if(!out&&was&&sel.size>1)pick(f,{});else if(!out&&nm)slowRn(()=>{if(sel.size==1&&sel.has(f.p)){focus=anchor=f.p;rename()}})});return}
 const base=e.ctrlKey?new Set(sel):new Set;if(!e.ctrlKey){sel.clear();paint()}let box=null,mx=sx,my=sy,tm=0;const x0=sx-r.left+M.scrollLeft,y0=sy-r.top+M.scrollTop;
 const upd=()=>{const x1=Math.max(0,Math.min(M.scrollWidth,mx-r.left+M.scrollLeft)),y1=Math.max(0,Math.min(M.scrollHeight,my-r.top+M.scrollTop)),l=Math.min(x0,x1),t=Math.min(y0,y1),w=Math.abs(x1-x0),h=Math.abs(y1-y0);box.style.cssText=`left:${Math.max(0,l)}px;top:${t}px;width:${w}px;height:${h}px`;sel=new Set(base);const[a,b]=span(l-14,t-14,l+w-14,t+h-14);for(let i=a;i<b;i++){const q=pos(i);if(q.x+14<l+w&&q.x+14+(geo.flow?geo.iw[i]:geo.w)>l&&q.y+14<t+h&&q.y+14+geo.h>t){sel.add(L[i].p);focus=anchor=L[i].p}}for(const el of els.values())el.className=cls(el._f);foot()};
 track(m=>{mx=m.clientX;my=m.clientY;if(!box){if(Math.hypot(mx-sx,my-sy)<5)return;box=document.createElement('div');box.className='mq';M.append(box);tm=setInterval(()=>{const f=geo.flow,d=(f?mx<r.left+20:my<r.top+20)?-18:(f?mx>r.right-20:my>r.bottom-20)?18:0;if(d){if(f)M.scrollLeft+=d;else M.scrollTop+=d;upd()}},16)}upd()},()=>{clearInterval(tm);if(box){box.remove();rQuick()}})};
M.ondblclick=e=>{const f=fileAt(e);if(f&&e.target.id!='rn')openIt(f)};
M.onauxclick=e=>{const f=fileAt(e);if(e.button==1&&f?.d)addTab(f.p)};M.onmousedown=e=>{if(e.button==1)e.preventDefault()};
/* lăn chuột trong danh sách nhỏ: cuộn ngang, lướt êm */
function glide(){if(wx==null)return;const d=wx-M.scrollLeft,was=M.scrollLeft;if(Math.abs(d)<2||calm()){M.scrollLeft=wx;wx=null;return}M.scrollLeft+=Math.sign(d)*Math.max(1,Math.abs(d)*.28);if(M.scrollLeft==was){wx=null;return}requestAnimationFrame(glide)}
M.addEventListener('wheel',e=>{if(!e.ctrlKey){if(!geo.flow||e.deltaX||!e.deltaY)return;e.preventDefault();const on=wx!=null;wx=Math.max(0,Math.min(M.scrollWidth-M.clientWidth,(on?wx:M.scrollLeft)+e.deltaY*1.6));if(!on)glide();return}e.preventDefault();const s=$('#size');s.value=+s.value+(e.deltaY<0?4:-4);setSize()},{passive:false});
function setSize(quiet){if(+$('#size').value<3)$('#size').value=0;const v=+$('#size').value,far=at()>20,was=!!geo.flow,i=L[span(M.scrollLeft-14,M.scrollTop-14,0,0)[0]];px=Math.round(16*Math.pow(32,v/100));$('#size').style.setProperty('--fill',v+'%');$('#so').textContent=v?px+'px':'List';$('#s1').classList.toggle('on',!v);$('#s2').classList.toggle('on',v==MID);if(quiet)return;layout();if(was!=!!geo.flow)for(const t of tabs)if(t!=act)t.top=0;if(i){const q=pos(L.indexOf(i));scrollTo1(far?geo.flow?q.x:q.y+14:0);draw()}keep('size',v)}
const MID=60,sizeTo=v=>{$('#size').value=v;setSize();M.focus({preventScroll:true})};$('#s1').onclick=()=>sizeTo(0);$('#s2').onclick=()=>sizeTo(MID);
$('#size').oninput=()=>setSize();

/* ---- thao tác file ---- */
const items=n=>n+(n==1?' item':' items');
const many=a=>a.length>1?items(a.length):nameOf(a[0]);
async function setClip(cut){const a=[...sel].filter(p=>!isRoot(p));if(!a.length)return;await call('clip',{paths:a,cut});cutSet=new Set(cut?a.map(low):[]);paint();toast((cut?'Cut ':'Copied ')+many(a)+'. Open another folder and press Ctrl+V')}
async function paste(dest=act.path){const c=await call('clipGet');if(!c.paths.length)return toast('No files copied yet');await xfer(c.paths,dest,c.cut,1);cutSet.clear();paint()}
async function xfer(a,dest,move,fromClip){if(!dest)return toast('Open a drive or folder before pasting');dest=norm(dest);if(move)a=a.filter(p=>!eq(up1(p),dest));if(!a.length)return;if(a.some(p=>inside(dest,p)))return toast('Can\'t put a folder into itself');
 const hit=await call('clash',{paths:a,dest});let choice;if(hit.length){choice=await askClash(hit,dest);if(!choice)return}if(move)free();await tell('job',{paths:a,dest,move,conflict:'both',choice,fromClip:!!fromClip})}
/* trùng tên: hỏi từng mục, hiện cả 2 bên để so. Ghi đè, bỏ qua, hoặc đổi tên mục mới thành _1, _2… "Don't ask again" = làm y vậy cho các mục còn lại. Hủy giữa chừng thì chưa chép gì */
async function askClash(h,dest){const ch={};for(let i=0;i<h.length;i++){const r=await askOne(h[i],dest,i,h.length);if(!r)return null;for(const x of r.all?h.slice(i):[h[i]])ch[x.src[0]]=[r.c,x.to];if(r.all)break}return ch}
const askOne=(x,dest,i,n)=>new Promise(ok=>{const left=n-i-1,f=a=>({p:a[0],n:nameOf(a[0]),d:a[1],s:a[2],t:a[3]}),O=f(x.old),N=f(x.src),im=v=>!v.d&&TH.has(extOf(v.n)),big=im(O)||im(N),kind=O.d!=N.d,
 side=(v,t,id)=>`<div class="cs"><small>${t}</small><div class="ct${big?' big':''}">${thumb(v,256)}</div><div>${v.d?'Folder':fsz(v.s)}<span id="${id}"></span></div><div>${fdt(v.t)}</div></div>`;
 const o=dlg(`<h2>${esc(x.name)} already exists</h2><p>in ${esc(nameOf(dest))}${n>1?` · ${i+1} of ${n}`:''}</p><div class="clash">${side(O,'Already there','d0')}${ic('al')}${side(N,'New','d1')}</div><div class="cn">Rename new to <b>${esc(x.to)}</b></div>${left?`<label class="ca"><input type="checkbox" id="same">Don't ask again, do the same for the other ${left}</label>`:''}<footer><button class="btn cl">Cancel</button><button class="btn" data-c="skip">Skip</button>${kind?'':`<button class="btn" data-c="over">${N.d?'Merge':'Overwrite'}</button>`}<button class="btn pri" data-c="both">Rename new</button></footer>`,()=>ok(null));
 [O,N].forEach((v,k)=>{if(!v.d&&DIM.has(extOf(v.n)))call('dim',{path:v.p}).then(d=>{const e=o.querySelector('#d'+k);if(d&&e)e.textContent=` · ${d[0]} × ${d[1]}`}).catch(()=>{})});
 const sm=o.querySelector('#same'),lab=()=>o.querySelectorAll('[data-c]').forEach(b=>b.textContent=({skip:'Skip',over:N.d?'Merge':'Overwrite',both:sm.checked?'Rename':'Rename new'})[b.dataset.c]+(sm.checked?' all':''));if(sm)sm.onchange=lab;
 o.querySelectorAll('[data-c]').forEach(b=>b.onclick=()=>{o.remove();M.focus();ok({c:b.dataset.c,all:!!sm?.checked})});o.querySelector('.pri').focus()});
async function del(forever,list){const a=(list||(sel.size?[...sel]:treeP&&eq(treeP,act.path)?[treeP]:[])).filter(p=>!isRoot(p));if(!a.length)return;free();rQuick();try{if(await call('del',{paths:a,forever:!!forever}))toast(forever?'Permanently deleted '+many(a):'Moved to Recycle Bin: '+many(a)+' · Ctrl+Z to restore')}catch(e){if(e.locked)return lockBox(a,e.locked,forever?'permanently deleted':'deleted',()=>del(forever,a));toast(e.message)}M.focus()}
async function undo(){if(full)shut();free();try{const t=await call('undo');if(t)toast(t)}catch(e){toast(e.message);if(!query)load()}}
/* thư mục đổi chỗ / đổi tên: tab và bookmark đi theo */
/* lost: tab vừa phải lùi ra vì thư mục biến mất trước khi biết nó dời đi đâu, giờ biết rồi thì đưa tab tới đúng chỗ */
function moved(a,b){const nk=k=>low(b)+k.slice(a.length);for(const k of[...open])if(k&&inside(k,a)){open.delete(k);open.add(nk(k))}for(const[k,v]of[...kids])if(k&&inside(k,a)){kids.delete(k);kids.set(nk(k),v.map(([p,h])=>[b+p.slice(a.length),h]))}
 for(const t of tabs){const l=t.lost;if(l&&eq(t.path,l.to)&&inside(l.from,a)){t.path=b+l.from.slice(a.length);t.lost=null}else if(inside(t.path,a))t.path=b+t.path.slice(a.length)}const k=ui.marks||[];if(k.some(m=>inside(m.p,a)))setMarks(k.map(m=>inside(m.p,a)?{...m,p:b+m.p.slice(a.length),n:eq(m.p,a)&&m.n==nameOf(a)?nameOf(b):m.n}:m))}
/* sau khi xóa / hoàn tác, mọi cửa sổ: rời thư mục không còn, làm mới Tree và danh sách, chọn mục vừa lấy lại */
on.fs=async m=>{if(!act)return;noThumb.clear();const gone=m.gone||[],ren=m.ren||[],back=[...m.back||[],...ren.map(r=>r[1])],was=act.path;for(const[a,b]of ren)moved(a,b);for(const t of tabs)for(const g of gone)if(inside(t.path,g)){t.path=up1(g);t.cache=null}
 for(const p of sel)if(gone.some(g=>inside(p,g)))sel.delete(p);if(act.path!=was){act.cache=null;act.shown=0;sel.clear();clearQ()}
 const d=new Set([...gone,...back,...ren.map(r=>r[0])].map(up1));for(const p of[...d])d.add(up1(p));for(const p of d)if(p&&kids.has(low(p)))await loadKids(p,1);chrome2();saveTabs();if(renaming)return;
 if(query){L=L.filter(f=>!gone.some(g=>inside(f.p,g)));if(back.length)search();else show();return}await load();const a=back.filter(p=>L.some(f=>f.p==p));if(a.length&&document.hasFocus()){sel=new Set(a);anchor=focus=a[0];reveal(a[0]);paint()}};
let renaming=0;
function rename(){if(!sel.size&&treeP&&eq(treeP,act.path)&&!isRoot(treeP))return renameTree(treeP);const f=cur1();if(!f||f.drv)return;reveal(f.p);const el=els.get(f.p)?.querySelector('.nm');if(!el)return;free();renaming=1;const old=el.innerHTML,wrap=getComputedStyle(el).whiteSpace!='nowrap';/* dạng ô: tên dài thì tự xuống dòng; dạng danh sách: 1 dòng */el.innerHTML=wrap?'<textarea id="rn" rows="1" spellcheck="false"></textarea>':'<input id="rn" spellcheck="false">';const i=el.firstChild;i.value=f.n;
 const fit=()=>{if(!wrap)return;if(/[\r\n]/.test(i.value)){const c=i.selectionStart;i.value=i.value.replace(/[\r\n]+/g,' ');i.setSelectionRange(c,c)}i.style.height='0';i.style.height=i.scrollHeight+2+'px';i.classList.toggle('big',i.scrollHeight>40)};i.oninput=fit;fit();i.focus();const k=f.n.lastIndexOf('.');i.setSelectionRange(0,f.d||k<1?f.n.length:k);let d=0;
 const ok=async s=>{if(d)return;d=1;renaming=0;const v=i.value.trim();el.innerHTML=old;M.focus();if(s&&v&&v!=f.n)renameTo(f,v);else{load();freshTree(act.path)}};
 i.onblur=()=>ok(1);i.onpointerdown=i.ondblclick=e=>e.stopPropagation();i.onkeydown=e=>{e.stopPropagation();if(e.key=='Enter'){e.preventDefault();ok(1)}if(e.key=='Escape')ok(0)}}
/* tên mới hiện ngay khi bấm Enter, việc đổi thật chạy phía sau; hỏng thì trả lại tên cũ. File đang bị app khác giữ thì hiện bảng lockBox rồi thử lại */
let saving=0;
function swapName(f,p,n){const o=f.p,e=els.get(o);if(e){els.delete(o);els.set(p,e);const x=e.querySelector('.nm .tx');if(x)x.innerHTML=hl(n)}f.p=p;f.n=n;if(sel.delete(o))sel.add(p);if(focus==o)focus=p;if(anchor==o)anchor=p;if(geo.flow)layout();metaOnly()}
async function renameTo(f,v){f=L.find(x=>x.p==f.p)||f;const old=f.p,on=f.n,dir=up1(old),np=join(dir,v),tab=act,at=act.path,quick=!L.some(x=>x!=f&&eq(x.p,np));saving++;if(quick)swapName(f,np,v);let err;try{await call('rename',{path:old,name:v})}catch(e){err=e}finally{saving--}
 if(err){if(quick&&f.p==np)swapName(f,old,on);if(err.locked)lockBox([old],err.locked,'renamed',()=>renameTo(f,v));else toast(err.message);if(!renaming&&!query)load();return}
 if(f.d){for(const t of tabs)if(inside(t.path,old))t.path=np+t.path.slice(old.length);for(const k of[...open])if(k&&inside(k,old)){open.delete(k);open.add(low(np)+k.slice(old.length))}freshTree(dir)}const a=ui.marks||[];if(a.some(m=>inside(m.p,old)))setMarks(a.map(m=>inside(m.p,old)?{...m,p:np+m.p.slice(old.length),n:m.n==on&&eq(m.p,old)?v:m.n}:m));
 if(act!=tab||!eq(act.path,at))return;/* đã sang chỗ khác */
 const e=els.get(np),im=e?.querySelector('img.t');if(e&&(extOf(on)!=extOf(v)||im&&!(im.complete&&im.naturalWidth))){e.remove();els.delete(np)}
 if(renaming)return;/* đang gõ tên mục khác: gõ xong sẽ tự tải lại */
 if(query){if(f.p!=np){f.p=np;f.n=v}draw();return}const mine=sel.size==1&&sel.has(np);if(saving)return draw();await load();if(mine&&sel.size<2&&!renaming&&eq(act.path,at)){sel=new Set([np]);anchor=focus=np;reveal(np);paint()}if(f.d)syncTree()}
/* file đang bị app khác giữ: cho biết app nào, chuyển qua app đó, tắt app chạy ngầm còn sót. Hết bị giữ thì tự làm tiếp */
function lockBox(paths,apps,verb,retry){let on=1,T;const end=()=>{on=0;clearTimeout(T)},o=dlg(`<h2>${esc(many(paths))} is in use</h2><p></p><div class="lk"></div><footer><button class="btn cl">Cancel</button><button class="btn pri" id="lr">Try again</button></footer>`,end),go=()=>{if(!on)return;end();o.remove();M.focus();retry()};let had=apps.length,sig;
 const draw=a=>{const k=JSON.stringify(a);if(k==sig)return;sig=k;o.querySelector('p').textContent=a.length?`Close it in the app below. It will be ${verb} as soon as it is free.`:'Windows can\'t tell which app is using it. Close the apps that may have it open, then try again.';
  o.querySelector('.lk').innerHTML=a.map((x,i)=>`<div class="row">${ic('app')}<span><b>${esc(x.name)}</b><small>${esc(x.window?x.title:x.end?'No window, still running in the background':'Part of Windows or M Stack')}</small></span>${x.window?`<button class="btn" data-go="${i}">Switch to app</button>`:x.end?`<button class="btn" data-end="${i}">End app</button>`:''}</div>`).join('');
  o.querySelectorAll('[data-go]').forEach(b=>b.onclick=()=>tell('lockGo',{paths,pid:a[b.dataset.go].pid}));
  o.querySelectorAll('[data-end]').forEach(b=>b.onclick=()=>{if(!b._sure){b._sure=1;b.textContent='End it? Unsaved work is lost';b.classList.add('warn');return}const x=a[b.dataset.end];b.disabled=true;call('lockEnd',{paths,pid:x.pid,start:x.start}).then(check).catch(e=>{toast(e.message);sig='';draw(a)})})};
 const check=async()=>{clearTimeout(T);if(!on)return;const a=await call('lockFind',{paths}).catch(()=>null);if(!on)return;if(a){if(had&&!a.length)return go();had=had||a.length;draw(a)}T=setTimeout(check,1200)};
 draw(apps);o.querySelector('#lr').onclick=go;o.querySelector('#lr').focus();T=setTimeout(check,1200)}
async function newFolder(){if(!act.path||query)return toast('Open a folder first');try{const t=act,dir=act.path,n=await call('mkdir',{path:dir}),p=join(dir,n);if(act!=t||act.path!=dir)return;if(!L.some(f=>f.p==p)){L.push({p,n,d:1,s:0,t:Date.now(),h:0});sortL(L);show()}sel=new Set([p]);anchor=focus=p;reveal(p);paint();rename();freshTree(dir)}catch(e){toast(e.message)}}
const copyText=t=>{call('clipText',{text:t});toast('Copied: '+t)};
const ARC=new Set(['zip','rar','7z','tar']),isArc=p=>ARC.has(extOf(p));
const TAG=crypto.randomUUID();/* chỉ cửa sổ đã bấm giải nén mới hỏi mật khẩu */
function archive(kind){const a=[...sel].filter(p=>!isRoot(p)&&(kind!='extract'||isArc(p)));if(!a.length)return toast(kind=='extract'?'Select a .zip, .rar, .7z or .tar file first':'Select the files or folders to compress first');tell('pack',{kind,tag:TAG,paths:a,dest:query?up1(a[0]):act.path})}
const A={tab:()=>addTab(cur1()?.d?cur1().p:act.path),quick:showFull,copy:()=>setClip(0),cut:()=>setClip(1),paste:()=>paste(),rename,path:()=>copyText(sel.size?[...sel].join('\n'):act.path),star:()=>{const f=cur1();f?star(f.p,!f.d):star(act.path)},zip:()=>archive('zip'),rar:()=>archive('rar'),unzip:()=>archive('extract'),with:()=>{const f=cur1();if(f&&!f.d)tell('openWith',{path:f.p})},newf:newFolder,del:()=>del()};

/* ---- menu chuột phải ---- */
let mn=null;const noMenu=()=>{mn?.remove();mn=null};
function popMenu(x,y,list){noMenu();mn=document.createElement('div');mn.className='menu';mn.innerHTML=list.map((l,i)=>!l?'<hr>':l.dots?`<div class="dots">${l.dots.map(c=>`<button data-i="${i}" data-c="${c}" style="--c:${c}" title="Change color" aria-label="Color ${c}"></button>`).join('')}</div>`:`<button data-i="${i}" ${l[4]?`disabled title="${esc(l[4])}"`:''}>${ic(l[1])}<span class="el">${esc(l[0])}</span><kbd>${l[3]||''}</kbd></button>`).join('');document.body.append(mn);mn.style.left=Math.max(4,Math.min(x,innerWidth-264))+'px';mn.style.top=Math.max(4,Math.min(y,innerHeight-mn.offsetHeight-6))+'px';mn.onclick=e=>{const b=e.target.closest('button');if(!b)return;const l=list[b.dataset.i];if(l[4])return;noMenu();l.dots?l.fn(b.dataset.c):l[2]()};mn.oncontextmenu=e=>e.preventDefault()}
addEventListener('pointerdown',e=>{if(mn&&!mn.contains(e.target))noMenu();const p=$('.pop');if(p&&!p.contains(e.target)&&!e.target.closest('#job'))p.remove()},true);addEventListener('blur',noMenu);
/* Kết quả tìm kiếm: mở thư mục chứa file và chọn sẵn file đó. Các file nằm ở nhiều thư mục khác nhau thì mục này bị mờ */
const locItem=()=>{const a=[...sel],d=up1(a[0]);return['Open file location','folder',()=>{go(d,{pick:a[0]});sel=new Set(a);paint()},'',a.some(p=>!eq(up1(p),d))?'The selected files are in different folders':'']};
/* Properties luôn nằm cuối menu. Không chọn gì thì xem thư mục đang mở */
const props=a=>{a=a||(sel.size?[...sel]:act.path?[act.path]:[]);if(a.length)showProps(a)},propItem=a=>['Properties','info',()=>props(a),a?'':'Alt+Enter'];
/* bảng Properties của app, cùng màu với giao diện; Advanced mở bảng đầy đủ của Windows */
let pTag=0,pSize=null;on.propSize=m=>{if(m.tag==pTag)pSize?.(m,1)};
async function showProps(a){if(full)shut();const tag=++pTag,one=a.length==1,p=a[0],drv=one&&isRoot(p),num=n=>n.toLocaleString('en'),big=b=>fsz(b)+(b<1024?'':` (${num(b)} bytes)`);let i=null,v=null;
 try{if(drv){const d=(await call('drives')).find(d=>eq(d.path,p));v={p,n:d?.name||p,d:1,drv:1,total:d?.total||0,free:d?.free||0}}else if(one){i=await call('propInfo',{path:p});v={p,n:nameOf(p),d:i.dir?1:0,s:i.size,t:i.modified}}}catch(e){return toast(e.message)}
 if(tag!=pTag)return;const ups=new Set(a.map(x=>low(up1(x)))),r=(k,t,id='')=>`<dt>${k}</dt><dd${id&&` id="${id}"`}>${t}</dd>`,loc=ups.size>1?'Different folders':up1(p),sum=!one||v.d&&!drv,im=one&&!v.d&&DIM.has(extOf(v.n));
 const o=dlg(`<div class="ph"><div class="pi">${one?thumb(v,96):ic('copy')}</div><h2>${esc(one?v.n:num(a.length)+' items')}</h2></div><dl class="pl">${one?r('Type',ty(v)):''}${drv?r('Used',big(v.total-v.free))+r('Free',big(v.free))+r('Capacity',big(v.total)):(loc?r('Location',esc(loc)):'')+r('Size',sum?'Calculating…':big(v.s),'ps')+(sum?r('Contains','…','pc'):'')}${im?r('Dimensions','…','pd'):''}${i?r('Created',fdt(i.created))+r('Modified',fdt(i.modified)):''}</dl>${i?`<div class="pa">${i.dir?'':`<label><input type="checkbox" data-a="ro" ${i.ro?'checked':''}>Read-only</label>`}<label><input type="checkbox" data-a="hid" ${i.hid?'checked':''}>Hidden</label></div>`:''}<footer><button class="btn" id="adv" title="Open the full Windows Properties">Advanced…</button><button class="btn pri cl">Close</button></footer>`,()=>{pTag++;pSize=null;if(sum)call('propStop')});
 o.firstChild.setAttribute('aria-label','Properties');o.querySelector('.cl').focus();o.querySelector('#adv').onclick=()=>{o._off();tell('props',{paths:a})};
 o.querySelectorAll('[data-a]').forEach(c=>c.onchange=()=>{const on=c.checked;call('setAttr',{path:p,attr:c.dataset.a,on}).catch(e=>{c.checked=!on;toast(e.message)})});
 if(im)call('dim',{path:p}).catch(()=>null).then(d=>{const e=o.querySelector('#pd');if(d)e.textContent=d[0]+' × '+d[1];else{e.previousSibling.remove();e.remove()}});
 if(sum){pSize=(m,more)=>{o.querySelector('#ps').textContent=big(m.size)+(more?'…':'');o.querySelector('#pc').textContent=`${num(m.files)} ${m.files==1?'file':'files'}, ${num(m.dirs)} ${m.dirs==1?'folder':'folders'}`+(more?'…':'')};call('propSize',{paths:a,tag}).then(m=>{if(m&&tag==pTag)pSize(m)}).catch(e=>{if(tag==pTag)o.querySelector('#ps').textContent=e.message})}}
const native=()=>tell('shellMenu',{paths:[...sel],dir:act.path||'C:\\'}).then(()=>!query&&load());
M.oncontextmenu=e=>{if(e.target.id=='rn')return;e.preventDefault();const f=fileAt(e);if(f&&!sel.has(f.p)){sel=new Set([f.p]);anchor=focus=f.p;paint()}else if(f)focus=f.p;else if(!f){sel.clear();paint()}
 if(e.shiftKey&&(act.path||f))return native();
 const ok=k=>f?k!='newf'&&(k!='with'||!f.d&&sel.size==1)&&(k!='unzip'||[...sel].every(isArc)&&!f.d)&&(k!='paste'||f.d&&sel.size==1)&&!(k=='tab'&&!f.d)&&!(f.drv&&['cut','copy','del','rename','quick','zip','rar'].includes(k)):['tab','paste','path','star','newf'].includes(k)&&act.path;
 const list=menuList().filter(m=>m[1]&&(m[2]?f:ok(m[0]))).map(m=>{if(m[2])return[m[2].n,'app',()=>tell('runWith',{exe:m[2].exe,paths:[...sel],dir:act.path||'C:\\'})];const x=MENU.find(x=>x[0]==m[0]);return m[0]=='paste'&&f?[x[1],x[2],()=>paste(f.p),x[3]]:[x[1],x[2],A[m[0]],x[3]]});
 if(f&&query)list.unshift(locItem());
 if(f?.drv)list.push(hideItem([...sel].filter(isRoot)));else if(!f&&!act.path&&!query)list.push(...showItems());
 popMenu(e.clientX,e.clientY,[...list,...list.length?[0]:[],...act.path||f?[['Windows menu…','more',native,'Shift+Right-click']]:[],['Customize menu…','sliders',custom],...act.path||f?[propItem()]:[]])};

/* ---- kéo thả file ---- */
let drag=null,dropEl=null,tabT=0;
on.dragging=m=>drag=m.paths;on.dragOver=()=>{drag=null;hot(null)};
const hot=el=>{if(el==dropEl)return;dropEl?.classList.remove('dropto');dropEl=el;el?.classList.add('dropto')};
function target(e){const t=e.target.closest?.('.it,.tn,.mark,.tab,.addr button,.marks,.main');if(!t)return null;if(t.classList.contains('it')){const f=t._f;return f.d&&!drag?.includes(f.p)?{el:t,p:f.p}:act.path&&!query?{el:M,p:act.path}:null}if(t.classList.contains('tab')){const k=tabs.find(x=>x.id==t.dataset.t);if(k&&k!=act&&!tabT)tabT=setTimeout(()=>{tabT=0;pickTab(k)},550);return k?.path?{el:t,p:k.path}:null}if(t.classList.contains('mark')){const m=ui.marks[t.dataset.i];return m.file?null:{el:t,p:m.p}}if(t.id=='marks')return{el:t,pin:1};if(t==M)return act.path&&!query?{el:M,p:act.path}:null;return t.dataset.p?{el:t,p:t.dataset.p}:null}
const sameRoot=(a,b)=>low(a.slice(0,2))==low(b.slice(0,2)),isMove=(a,d,e)=>e.shiftKey||!e.ctrlKey&&a.every(p=>sameRoot(p,d));
addEventListener('dragover',e=>{if(!e.dataTransfer.types.includes('Files'))return;e.preventDefault();const t=target(e);if(!e.target.closest?.('.tab')){clearTimeout(tabT);tabT=0}hot(t?.el||null);e.dataTransfer.dropEffect=!t?'none':t.pin?'link':drag&&isMove(drag,t.p,e)?'move':'copy'});
addEventListener('dragleave',e=>{if(!e.relatedTarget){hot(null);clearTimeout(tabT);tabT=0}});
addEventListener('drop',async e=>{e.preventDefault();clearTimeout(tabT);tabT=0;const t=target(e),k={shiftKey:e.shiftKey,ctrlKey:e.ctrlKey};hot(null);if(!t)return;let a=drag,own=!!a;drag=null;
 if(!a){const files=[...e.dataTransfer.files];if(!files.length)return;a=await new Promise((ok,no)=>{const id=++cid;wait.set(id,[ok,no]);wv.postMessageWithAdditionalObjects({id,cmd:'dropped'},files)})}
 a=a.filter(Boolean);if(!a.length)return;if(t.pin){const s=await call('stat',{paths:a});const m=(ui.marks||[]).slice();a.forEach((p,i)=>{if(s[i]&&!m.some(x=>eq(x.p,p)))m.push({p,n:nameOf(p),c:COLORS[m.length%5],file:s[i][0]?0:1})});return setMarks(m)}
 xfer(a,t.p,own?isMove(a,t.p,k):k.shiftKey)});

/* ---- kéo đổi chỗ + tách / gộp tab ---- */
function flip(c,fn){const top=new Map([...c.children].map(e=>[e,[e.offsetLeft,e.offsetTop]]));fn();for(const e of c.children){if(e.classList.contains('dragging')||!top.has(e))continue;const[x,y]=top.get(e),dx=x-e.offsetLeft,dy=y-e.offsetTop;if(dx||dy)e.animate([{transform:`translate(${dx}px,${dy}px)`},{transform:'none'}],{duration:calm()?0:220,easing:'cubic-bezier(.22,1,.36,1)'})}}
function track(mv,end){const fin=e=>{removeEventListener('pointermove',mv);removeEventListener('pointerup',fin);removeEventListener('pointercancel',fin);end?.(e)};addEventListener('pointermove',mv);addEventListener('pointerup',fin);addEventListener('pointercancel',fin);return fin}
function settle(el){const t=el.style.transform;el.classList.remove('dragging');el.style.transform='';el.animate([{transform:t||'none'},{transform:'none'}],{duration:calm()?0:220,easing:'cubic-bezier(.22,1,.36,1)'})}
function dragSort(c,q,ax,done){c.addEventListener('pointerdown',e=>{const el=e.target.closest(q);if(!el||e.button||e.target.closest('input,.ib'))return;const X=ax=='x',O=X?'offsetLeft':'offsetTop',S=X?'offsetWidth':'offsetHeight',at=m=>X?m.clientX:m.clientY,r=el.getBoundingClientRect(),off=at(e)-(X?r.left:r.top);let d=0;c._d=0;
 track(m=>{if(!d&&Math.abs(at(m)-at(e))<5)return;if(!d){d=c._d=1;el.classList.add('dragging')}const b=c.getBoundingClientRect(),y=at(m)-off-(X?b.left-c.scrollLeft:b.top-c.scrollTop),mid=y+el[S]/2,bf=[...c.querySelectorAll(q)].filter(n=>n!=el).find(n=>mid<n[O]+n[S]/2)||null;if(el.nextElementSibling!=bf)flip(c,()=>c.insertBefore(el,bf));el.style.transform=X?`translateX(${y-el[O]}px)`:`translateY(${y-el[O]}px)`},()=>{if(d){settle(el);done();setTimeout(()=>c._d=0)}})})}
const Tb=$('#tabs');let torn=null;
Tb.onpointerdown=e=>{const el=e.target.closest('.tab');if(!el||e.target.closest('.x')||e.button)return;const t=tabs.find(t=>t.id==el.dataset.t),sx=e.clientX,sy=e.clientY,off=sx-el.getBoundingClientRect().left;let d=0;if(t!=act)pickTab(t);const cur=()=>Tb.querySelector(`[data-t="${t.id}"]`);
 const stop=track(m=>{const el=cur();if(!el)return stop(m);if(!d&&Math.hypot(m.clientX-sx,m.clientY-sy)<5)return;if(!d){d=1;el.classList.add('dragging')}const S=$('#strip').getBoundingClientRect();
  if(m.clientY-sy>46||m.clientY<-12||m.clientX<S.left-90||m.clientX>S.right+130){d=0;const i=tabs.indexOf(t);order();act.top=at();torn={i,id:t.id};const pk=pack(t),left=tabs.length-1;if(left){tabs.splice(tabs.indexOf(t),1);act=null;pickTab(tabs[Math.min(i,tabs.length-1)])}else settle(el);stop(m);call('tear',{tab:{...pk,id:t.id},left});return}
  const base=Tb.getBoundingClientRect().left,x=Math.max(0,m.clientX-off-base),mid=x+el.offsetWidth/2,o=[...Tb.children].filter(n=>n!=el),bf=o.find(n=>mid<n.offsetLeft+n.offsetWidth/2)||null;if(el.nextElementSibling!=bf)flip(Tb,()=>Tb.insertBefore(el,bf));el.style.transform=`translateX(${x-el.offsetLeft}px)`},
 ()=>{const el=cur();if(d&&el){order();settle(el);saveTabs()}})};
const order=()=>{const o=[...Tb.children].map(n=>tabs.find(t=>t.id==n.dataset.t)).filter(Boolean);if(o.length==tabs.length)tabs=o};
Tb.onclick=e=>{const x=e.target.closest('.x');if(x)closeTab(tabs.find(t=>t.id==x.parentNode.dataset.t))};
Tb.onauxclick=e=>{const x=e.target.closest('.tab');if(e.button==1&&x)closeTab(tabs.find(t=>t.id==x.dataset.t))};
Tb.oncontextmenu=e=>{e.preventDefault();const x=e.target.closest('.tab');if(!x)return;const t=tabs.find(t=>t.id==x.dataset.t);popMenu(e.clientX,e.clientY,[['Duplicate tab','copy',()=>addTab(t.path)],...tabs.length>1?[['Move to new window','open',()=>{const k=pack(t);closeTab(t);closed.pop();call('newWindow',{tab:k})}],['Close other tabs','x',()=>{tabs=[t];pickTab(t)}]]:[],['Close tab','x',()=>closeTab(t),'Ctrl+W']])};
const slot=x=>{const o=[...Tb.children].filter(n=>!n.classList.contains('ghost')),i=o.findIndex(n=>{const r=n.getBoundingClientRect();return x<r.left+r.width/2});return i<0?o.length:i};
on.tabOver=m=>{let g=Tb.querySelector('.ghost');$('#strip').classList.toggle('drop',!!m.tab);if(!m.tab)return g?.remove();if(!g){g=document.createElement('div');g.className='tab ghost';g.innerHTML=ic('folder')+`<span class="el">${esc(nameOf(m.tab.path))}</span>`}const i=slot(m.x),o=[...Tb.children].filter(n=>n!=g),bf=o[i]||null;if(!g.isConnected||g.nextElementSibling!=bf)flip(Tb,()=>Tb.insertBefore(g,bf))};
on.adopt=m=>{Tb.querySelector('.ghost')?.remove();$('#strip').classList.remove('drop');if(m.back){if(!tabs.some(t=>t.id==m.tab.id))addTab(m.tab.path,{b:m.tab.b,f:m.tab.f,top:m.tab.top},Math.min(torn?.i??tabs.length,tabs.length));torn=null;return}addTab(m.tab.path,{b:m.tab.b||[],f:m.tab.f||[],top:m.tab.top||0},slot(m.x))};

/* ---- hàng chờ copy ---- */
const live=j=>['wait','scan','run','pause'].includes(j.state),pct=j=>j.state=='done'?100:j.total?Math.min(100,j.done/j.total*100):0;
const jst=j=>{if(j.state=='wait')return'Waiting';if(j.state=='scan')return'Counting files…';if(j.state=='cancel')return'Cancelled';const s=`${fsz(j.done)} / ${fsz(j.total)}`;if(j.state=='done')return'Done'+(j.total?' · '+fsz(j.total):'');if(j.state=='error')return items(j.errorCount)+' failed';if(j.state=='pause')return'Paused · '+s;const r=j.speed>0?(j.total-j.done)/j.speed:0;return`${s} · ${fsz(Math.round(j.speed))}/s${r>1?' · '+(r<60?Math.ceil(r)+' sec':Math.ceil(r/60)+' min')+' left':''}`};
function rJobs(){const a=jobs.filter(live),b=$('#job');b.hidden=!jobs.length;if(a.length){const t=a.reduce((s,j)=>s+j.total,0),d=a.reduce((s,j)=>s+j.done,0),k=t?Math.min(100,d/t*100):0;b.innerHTML=`${ic('copy')}<div class="bar"><i style="width:${k}%"></i></div><span>${Math.round(k)}%</span>`}else b.innerHTML=ic('copy')+`<span>${jobs.some(j=>j.state=='error')?'Errors':'Done'}</span>`;
 const p=$('.pop');if(p)p.innerHTML='<h3>Queue</h3>'+jobs.map(j=>`<div class="jb"><div><span class="el" title="${esc(j.dest)}">${{zip:'Compress',rar:'Compress RAR',extract:'Extract'}[j.kind]||(j.move?'Move':'Copy')} ${esc(j.title)} → ${esc(j.dest)}</span>${['run','pause'].includes(j.state)?`<button class="ib" data-j="${j.id}" data-a="${j.state=='run'?'pause':'resume'}" title="${j.state=='run'?'Pause':'Resume'}">${ic(j.state=='run'?'pause':'play')}</button>`:''}<button class="ib" data-j="${j.id}" data-a="${live(j)?'cancel':'clear'}" title="${live(j)?'Cancel':'Remove from list'}">${ic('x')}</button></div><div class="bar"><i style="width:${pct(j)}%"></i></div><small>${jst(j)}</small>${j.errors.length?`<div class="err">${j.errors.map(esc).join('<br>')}</div>`:''}</div>`).join('')+(jobs.length?'':'<small>Nothing here yet</small>')}
$('#job').onclick=()=>{const o=$('.pop');if(o)return o.remove();const p=document.createElement('div');p.className='pop';p.onpointerdown=e=>{const b=e.target.closest('[data-j]');if(b)tell('jobAct',{job:+b.dataset.j,act:b.dataset.a})};document.body.append(p);rJobs()};
on.jobs=m=>{jobs=m.jobs;rJobs()};
on.jobDone=m=>{noThumb.clear();if(m.undo&&m.ren?.length)on.fs({ren:m.ren});if(m.state=='done')toast(m.undo?'Moved back: '+m.title:({zip:'Compressed ',rar:'Compressed ',extract:'Extracted '}[m.kind]||(m.move?'Moved ':'Copied '))+m.title+(m.kind?' · Ctrl+Z to undo':''));else if(m.askPw?.length&&m.tag==TAG)ask(m.wrongPw?'Wrong password, try again':'Password required',m.askPw.map(nameOf).join(', '),'').then(pw=>{tell('jobAct',{job:m.job,act:'clear'});if(pw)tell('pack',{kind:'extract',paths:m.askPw,dest:m.dest,pw,tag:TAG})});else if(m.state=='error')toast(`${items(m.errors)} failed. Click "Errors" below for details`);freshTree(m.dest);for(const p of m.from||[])if(kids.has(low(p)))freshTree(p);if(!query&&act&&(eq(act.path,m.dest)||m.move))load().then(()=>{if(eq(act.path,m.dest)&&document.hasFocus()&&!renaming){const a=m.created.filter(p=>L.some(f=>f.p==p));if(a.length){sel=new Set(a);anchor=focus=a[0];reveal(a[0]);paint()}}})};

/* ---- hộp thoại ---- */
function dlg(h,off){$('.ov')?.remove();const o=document.createElement('div');o.className='ov';o.innerHTML=`<div class="dlg" role="dialog" aria-modal="true">${h}</div>`;document.body.append(o);o._off=()=>{o.remove();off?.();M.focus()};o.onclick=e=>{if(e.target==o||e.target.closest('.cl'))o._off()};return o}
const ask=(t,p,v)=>new Promise(ok=>{const o=dlg(`<h2>${esc(t)}</h2><p>${esc(p)}</p><input type="text" spellcheck="false"><footer><button class="btn cl">Cancel</button><button class="btn pri">OK</button></footer>`,()=>ok(null)),i=o.querySelector('input'),y=()=>{const s=i.value.trim();o.remove();ok(s||null);M.focus()};i.value=v||'';i.select();i.focus();o.querySelector('.pri').onclick=y;i.onkeydown=e=>{if(e.key=='Enter')y()}});
function custom(){const set=a=>keep('menu',a,1),a=menuList();const o=dlg(`<h2>Customize right-click menu</h2><p>Untick to hide, drag to reorder. Add an app to open the selected files with it.</p><div class="sort" style="position:relative">${a.map(([k,v,x],i)=>{const m=x?[k,x.n,'app']:MENU.find(y=>y[0]==k);return`<div class="row" data-i="${i}">${ic('grip')}<input type="checkbox" ${v?'checked':''} aria-label="${esc(m[1])}">${ic(m[2])}<span class="el">${esc(m[1])}</span>${x?`<button class="ib" data-rm title="Remove this app">${ic('x')}</button>`:''}</div>`}).join('')}</div><footer><button class="btn" id="rs">Reset to default</button><button class="btn" id="ad">${ic('plus')}Add app</button><button class="btn pri cl">Done</button></footer>`),c=o.querySelector('.sort'),sv=()=>set([...c.children].map(r=>{const m=a[r.dataset.i];return[m[0],r.querySelector('input').checked?1:0,...m[2]?[m[2]]:[]]}));
 c.onchange=sv;c.onclick=e=>{if(e.target.closest('[data-rm]')){e.target.closest('.row').remove();sv();custom()}};dragSort(c,'.row','y',sv);o.querySelector('#rs').onclick=()=>{set(a.filter(m=>m[2]).concat());set([...MENU.map(m=>[m[0],1]),...a.filter(m=>m[2])]);custom()};
 o.querySelector('#ad').onclick=async()=>{const exe=await call('pickExe');if(!exe)return;const n=await ask('Name shown in the menu',exe,'Open with '+nameOf(exe).replace(/\.\w+$/,''));if(n){set([...menuList(),['app'+Date.now(),1,{n,exe}]])}custom()}}
const KEYS=[['Ctrl+T / Ctrl+W','New tab / close tab'],['Ctrl+Shift+T','Reopen closed tab'],['Ctrl+Tab','Next tab'],['Drag a tab out','New window, drop on a tab bar to merge'],['Middle click','Open folder in new tab'],['Ctrl+F','Search this folder'],['Ctrl+Shift+F','Search all drives'],['Ctrl+L','Type a path'],['Space','Large view, ← → for other files'],['Ctrl+scroll','Change thumbnail size'],['Ctrl+C / X / V','Copy / cut / paste'],['Drag files','Same drive: move, other drive: copy. Hold Ctrl to copy, Shift to move'],['Ctrl+Z','Undo delete, move, rename, compress…'],['Ctrl+Shift+Z','Compress to ZIP'],['Ctrl+Shift+E','Extract'],['Ctrl+Shift+N','New folder'],['F2, or click the name again','Rename'],['Del / Shift+Del','Move to Recycle Bin / delete permanently'],['Ctrl+D','Add bookmark'],['Ctrl+B / Ctrl+Q','Show / hide Tree / Quick view'],['Alt+Enter','Properties'],['Shift+right-click','Windows menu'],['F5','Refresh'],['Type letters','Jump to the file starting with them']];
function keys(){const o=dlg(`<h2>Keyboard shortcuts</h2><p></p><div class="keys">${KEYS.map(k=>`<kbd>${k[0]}</kbd><span>${k[1]}</span>`).join('')}</div><footer><button class="btn" id="bs">Back to Settings</button><button class="btn pri cl">Close</button></footer>`);o.querySelector('#bs').onclick=settings}
const UPT={idle:'',checking:'Checking…',latest:'latest',available:'Update available',downloading:'Downloading…',dev:'Test build, updates are off',error:'Couldn\'t check, try again later'};let us={status:'idle'};
function settings(){const ck=(k,t)=>`<label class="row"><span>${t}</span><input type="checkbox" data-k="${k}" ${cfg[k]?'checked':''}></label>`;
 const o=dlg(`<h2>Settings</h2><p></p><div class="row"><span>Theme</span><select id="a1" aria-label="Theme"><option value="dark">Dark</option><option value="light">Light</option><option value="system">Match Windows</option></select></div>${ck('winE','Open Win+E with M Stack')}${ck('openFolders','Open folders from other apps with M Stack')}${ck('startup','Start with Windows')}${ck('background','Keep running in the background for faster opening')}<label class="row" title="When off, hidden files and Windows system files are also left out of search"><span>Show hidden files</span><input type="checkbox" id="hd" ${ui.hidden?'checked':''}></label>${(ui.noDrives||[]).map(p=>`<div class="row"><span>Hidden drive: ${esc(nameOf(p))}</span><button class="btn" data-drv="${esc(p)}">${ic('eye')}Show</button></div>`).join('')}<div class="row"><span>Right-click menu</span><button class="btn" id="a2">${ic('sliders')}Customize</button></div><div class="row"><span>Keyboard shortcuts</span><button class="btn" id="a3">${ic('kb')}View</button></div><div class="row"><span>Version ${esc(ver)} <b id="us" style="color:var(--green);font-weight:600"></b></span><button class="btn" id="a4">${ic('refresh')}Check for updates</button></div><footer><button class="btn pri cl">Done</button></footer>`);
 o.querySelector('#a1').value=cfg.theme;o.querySelector('#a1').onchange=e=>tell('set',{key:'theme',value:e.target.value});o.querySelectorAll('[data-k]').forEach(i=>i.onchange=()=>tell('set',{key:i.dataset.k,value:i.checked}));o.querySelector('#hd').onchange=e=>{keep('hidden',e.target.checked,1);kids.clear();load();syncTree()};o.querySelectorAll('[data-drv]').forEach(b=>b.onclick=()=>{setDrv([b.dataset.drv],0);b.closest('.row').remove()});o.querySelector('#a2').onclick=custom;o.querySelector('#a3').onclick=keys;o.querySelector('#a4').onclick=()=>tell('update',{});o.querySelector('#us').textContent=UPT[us.status]}
$('#set').onclick=settings;
const light=()=>document.documentElement.classList.contains('light');
function setTheme(l){document.documentElement.classList.toggle('light',l);$('#theme').innerHTML=ic(l?'moon':'sun')}
$('#theme').onclick=()=>{const v=light()?'dark':'light';setTheme(v=='light');tell('set',{key:'theme',value:v})};
on.theme=m=>setTheme(m.light);on.set=m=>cfg=m.set;
$('#upd').onclick=()=>us.status=='available'?askUpd():tell('update',{});
function askUpd(){const o=dlg(`<h2>New version ${esc(us.version)}</h2><p>M Stack will download it and reopen by itself.</p><footer><button class="btn cl">Later</button><button class="btn pri">Update</button></footer>`);o.querySelector('.pri').onclick=()=>{o.remove();tell('update',{apply:true})}}
on.update=m=>{const was=us.status;us=m;const u=$('#upd');u.className='ib upd'+({checking:' busy',downloading:' busy',latest:' ok',available:' new'}[m.status]||'');$('#lat').hidden=m.status!='latest';u.title='Check for updates'+(UPT[m.status]?' · '+(m.status=='latest'?'You have the latest version':m.status=='downloading'?`Downloading ${m.progress}%`:UPT[m.status]):'');const s=$('#us');if(s)s.textContent=m.status=='downloading'?`Downloading ${m.progress}%`:UPT[m.status];if(was!=m.status){if(m.status=='available')askUpd();if(m.status=='error'||m.status=='dev')toast(UPT[m.status])}};
let tm;function toast(s){$('.toast')?.remove();const t=document.createElement('div');t.className='toast';t.setAttribute('role','status');t.textContent=s;document.body.append(t);clearTimeout(tm);tm=setTimeout(()=>t.remove(),2600)}on.toast=m=>toast(m.text);

/* ---- khung cửa sổ ---- */
$('#wmin').onclick=()=>call('win',{act:'min'});$('#wmax').onclick=()=>call('win',{act:'max'});$('#wclose').onclick=()=>{saveNow();call('win',{act:'close'})};$('#edge').onpointerdown=()=>call('win',{act:'top'});
on.window=m=>{document.body.classList.toggle('maxi',m.max);$('#wmax').innerHTML=`<svg class="i" viewBox="0 0 10 10"><path d="${m.max?'M2.5 2.5v-2h7v7h-2M.5 2.5h7v7h-7z':'M.5.5h9v9h-9z'}"/></svg>`;$('#wmax').title=m.max?'Restore':'Maximize'};
const tog=(a,b,k)=>{const h=!$(a).hidden;$(a).hidden=$(b).hidden=h;$(k=='hideTree'?'#tt':'#qt').classList.toggle('on',!h);keep(k,k=='showQuick'?!h:h);if(h&&a=='#quick'){free();$('#quick').innerHTML=''}else rQuick()};
$('#tt').onclick=()=>tog('#tree','#sl','hideTree');$('#qt').onclick=()=>tog('#quick','#sr','showQuick');
document.querySelectorAll('.split').forEach(s=>s.onpointerdown=e=>{s.setPointerCapture(e.pointerId);s.classList.add('on');const q=s.dataset.v=='--qw';let v=0;s.onpointermove=m=>{v=Math.round(Math.max(160,Math.min(innerWidth*.45,q?innerWidth-m.clientX:m.clientX)));document.documentElement.style.setProperty(s.dataset.v,v+'px')};s.onpointerup=()=>{s.onpointermove=null;s.classList.remove('on');if(v)keep(q?'qw':'tw',v)}});

/* ---- tin từ C# ---- */
let chg=0;on.changed=async m=>{if(!act||query||renaming||saving||!eq(m.path,act.path))return;if(chg)return chg=2;chg=1;await load();await freshTree(act.path);if(chg==2){chg=0;on.changed({path:act.path})}else chg=0};
on.drives=async()=>{drives=await call('drives');await loadKids('',1);rTree();if(!act.path)load()};
on.index=m=>{if(query)search()};
on.ui=m=>{ui[m.key]=m.value;if(m.key=='marks')rMarks();if(m.key=='scope'&&act){rScope();if(query)search()}if(m.key=='noDrives')rDrives();if(m.key=='sort'){rSort();if(act&&!query){sortL(L);layout()}}if(m.key=='hidden'&&act){kids.clear();load();syncTree()}};
/* app khác nhờ chọn sẵn file trong thư mục vừa mở: đợi thư mục hiện ra rồi chọn */
let picked=null;
on.select=async m=>{picked={t:performance.now(),m};const a=m.paths.map(norm),d=up1(a[0]),S=f=>new Promise(r=>{let n=0;const t=()=>f()||n++>160?r(f()):setTimeout(t,50);t()});
 if(!await S(()=>inited&&act&&eq(act.path,d))){if(!inited)return;const t=tabs.find(t=>eq(t.path,d));if(t)pickTab(t);else addTab(d)}
 if(query)clearQ();const has=()=>L.filter(f=>a.some(p=>eq(p,f.p)));if(!await S(()=>eq(act.path,d)&&has().length==a.length)&&!has().length)return;if(renaming)return;sel=new Set(has().map(f=>f.p));anchor=focus=has()[0].p;reveal(focus);paint()};
on.openPath=m=>{if(!m.path){if(act.path||query)addTab('');return}call('stat',{paths:[m.path]}).then(([s])=>{if(!s)return toast('Not found: '+m.path);const d=s[0]?m.path:up1(m.path),t=tabs.find(t=>eq(t.path,norm(d)));if(t&&t==act&&s[0]&&picked&&performance.now()-picked.t<3000&&eq(up1(norm(picked.m.paths[0])),t.path))return;/* vừa được nhờ chọn file ở đây: giữ nguyên */if(t)pickTab(t);else addTab(d);if(!s[0])go(d,{hist:0,pick:norm(m.path)})})};
function applyUi(){for(const[k,v]of[['tw','--tw'],['qw','--qw']])if(ui[k])document.documentElement.style.setProperty(v,ui[k]+'px');$('#tree').hidden=$('#sl').hidden=!!ui.hideTree;/* Quick view tắt sẵn, bật rồi thì nhớ */$('#quick').hidden=$('#sr').hidden=!ui.showQuick;$('#tt').classList.toggle('on',!ui.hideTree);$('#qt').classList.toggle('on',!!ui.showQuick);$('#size').value=ui.size??60;setSize(1);rSort();rMarks()}
on.init=async m=>{ui=m.ui||ui;applyUi();on.window({max:m.max});const own=m.tabs,s=own?null:ui.tabs;let a=own?own:m.open?[{path:''}]:s?.list?.length?s.list:[{path:''}];tabs=a.map(t=>T(t.path,{b:t.b||[],f:t.f||[],top:t.top||0}));inited=true;act=null;pickTab(tabs[own||m.open?0:Math.min(Math.max(0,s?.on||0),tabs.length-1)]);if(m.open)openPath(m.open);M.focus();requestAnimationFrame(()=>requestAnimationFrame(()=>call('shown')))};

/* ---- bàn phím ---- */
let typ='',typT;
addEventListener('keydown',e=>{const k=e.key.toLowerCase(),c=e.ctrlKey;if(!act)return;if(k=='escape'){if(mn)return noMenu();if($('.ov'))return $('.ov')._off();if($('.pop'))return $('.pop').remove();if(full)return shut();if(query||$('#q').value){clearQ();act.shown=0;load(1);M.focus()}else if(cutSet.size){cutSet.clear();paint()}return}
 if($('.ov'))return;const hit=f=>{e.preventDefault();f()};
 if(c&&k=='f'||k=='f3')return hit(()=>{if(full)shut();setScope(c&&e.shiftKey?'all':'here');$('#q').select()});
 if(c&&k=='tab')return hit(()=>pickTab(tabs[(tabs.indexOf(act)+(e.shiftKey?tabs.length-1:1))%tabs.length]));
 if(c&&k=='t')return hit(()=>{if(e.shiftKey){const t=closed.pop();if(t)addTab(t.path,t)}else addTab('')});if(c&&k=='w')return hit(()=>closeTab(act));
 if(e.target.id=='q'){if(k=='arrowdown'||k=='enter')hit(()=>{M.focus();step(0);if(k=='enter'&&cur1())openIt(cur1())});return}if(e.target.tagName=='INPUT'&&e.target.type!='range'||e.target.tagName=='TEXTAREA'||e.target.tagName=='SELECT')return;
 if(c){const m={d:()=>star(act.path),b:$('#tt').onclick,q:$('#qt').onclick,l:editAddr,n:()=>e.shiftKey?newFolder():call('newWindow',{tab:{path:act.path}}),c:()=>e.shiftKey?A.path():A.copy(),x:A.cut,v:()=>paste(),z:()=>e.shiftKey?archive('zip'):undo(),e:()=>e.shiftKey&&archive('extract'),a:()=>{sel=new Set(L.map(f=>f.p));paint()},r:()=>load(),0:()=>sizeTo(MID)}[k];if(m)return hit(m);if(k>='1'&&k<='9'&&tabs[k-1])return hit(()=>pickTab(tabs[k-1]));if(!k.startsWith('arrow')&&k!='home'&&k!='end')return}
 if(e.altKey){const m={arrowleft:$('#bk').onclick,arrowright:$('#fwd').onclick,arrowup:$('#up').onclick,d:editAddr,enter:()=>props()}[k];if(m)hit(m);return}
 if(e.target.type=='range'||(e.target.tagName=='BUTTON'&&(k==' '||k=='enter')))return;
 const n=full?1:geo.cols,fl=!full&&geo.flow,pgs=fl?geo.rows*Math.max(1,geo.X.filter(v=>v<M.clientWidth).length-1):Math.max(1,Math.floor(M.clientHeight/(geo.h+geo.gap)))*n,x=e.shiftKey&&!full,tn=full?.querySelector('.vw')?._turn;
 const m={' ':()=>typ?type(' '):full?shut():showFull(),enter:()=>cur1()&&openIt(cur1()),backspace:()=>act.path&&$('#up').onclick(),f2:rename,f5:()=>{noThumb.clear();wipe();load();freshTree(act.path)},delete:()=>{if(full)shut();del(e.shiftKey)},contextmenu:()=>{const r=els.get(focus)?.getBoundingClientRect(),el=els.get(focus)||M;el.dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,clientX:(r?.left??200)+20,clientY:(r?.top??200)+20}))},arrowleft:()=>step(fl?-geo.rows:-1,x),arrowright:()=>step(fl?geo.rows:1,x),arrowup:()=>step(-n,x),arrowdown:()=>step(n,x),home:()=>step(-1e9,x),end:()=>step(1e9,x),pageup:()=>tn?tn(-1):step(-pgs,x),pagedown:()=>tn?tn(1):step(pgs,x)}[k];if(m)return hit(m);if(e.key.length==1&&!full)type(e.key)});
function type(ch){clearTimeout(typT);typT=setTimeout(()=>typ='',900);const same=typ&&[...typ].every(x=>x==ch);typ+=ch;const s=low(typ),i0=L.findIndex(f=>f.p==focus),find=(q,from)=>{for(let n=0;n<L.length;n++){const f=L[(from+n)%L.length];if(low(f.n).startsWith(q))return f}};const f=find(s,Math.max(0,typ.length>1?i0:i0+1))||(same&&find(low(ch),i0+1));if(f){sel=new Set([f.p]);anchor=focus=f.p;reveal(f.p);paint()}}
addEventListener('mouseup',e=>{if(e.button==3)back(act.b,act.f);if(e.button==4)back(act.f,act.b)});

/* ---- khởi động ---- */
for(const[i,n]of Object.entries({newtab:'plus',set:'gear',upd:'refresh',tt:'tree',bk:'al',fwd:'ar',up:'au',star:'star',qt:'panel',si:'search',s1:'list',s2:'grid'}))$('#'+i).innerHTML=ic(n);
setTheme(location.search=='?light');
const devShow=s=>{const d=$('#dev');d.hidden=false;d.className='dev'+(s?' '+s:'');d.textContent=s=='push'?'DEV · not pushed':s=='pull'?'DEV · update':'DEV';d.title=s=='push'?'Some changes are not on GitHub yet':s=='pull'?'GitHub has a newer version, run M Stack DEV.bat again to get it':'DEV build, everything is on GitHub'};on.dev=m=>devShow(m.state);
call('ready').then(r=>{hasRar=r.rar;if(r.dev)devShow(r.devState);ui=r.ui||{};cfg=r.set;ver=r.version;drives=r.drives;jobs=r.jobs;setTheme(r.light);if(!ui.marks)keep('marks',r.quick.map((q,i)=>({p:q.path,n:q.name,c:COLORS[i%5],file:0})),1);applyUi();rJobs();loadKids('').then(()=>{if(act)rTree()})});
