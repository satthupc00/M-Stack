(async()=>{const R=[],S=ms=>new Promise(r=>setTimeout(r,ms)),ok=(n,v,x)=>R.push((v?'PASS ':'FAIL ')+n+(x!=null?'  ['+x+']':'')),shot=n=>call('testShot',{name:n});
const until=async(f,ms=8000)=>{const t=performance.now();while(!f()){if(performance.now()-t>ms)return false;await S(20)}return Math.round(performance.now()-t)||1};
const key=(k,o={})=>(document.activeElement||document.body).dispatchEvent(new KeyboardEvent('keydown',{key:k,bubbles:true,cancelable:true,...o}));
const errs=[];addEventListener('error',e=>e.message&&errs.push(e.message));addEventListener('unhandledrejection',e=>errs.push(String(e.reason?.stack||e.reason)));
const D='E:\\Software\\0_Own_Software\\M Stack\\test-out\\data-set';
try{
 tabs=[act];pickTab(act);go('');await S(700);ok('This PC hiện ổ đĩa',L.length>0&&L.every(f=>f.drv),L.length);ok('logo',$('#logo').naturalWidth>0);ok('created by',document.body.textContent.includes('Created by Mondiro'));await shot('s1-pc');
 let t=performance.now();go(D+'\\many');await until(()=>L.length>=5000);ok('mở thư mục 5000 file',L.length>=5000,Math.round(performance.now()-t)+' ms, dựng '+els.size+' ô');
 M.scrollTop=40000;await S(200);ok('cuộn tới giữa vẫn có ô',els.size>5&&[...els.values()].some(e=>{const r=e.getBoundingClientRect(),m=M.getBoundingClientRect();return r.top>m.top&&r.bottom<m.bottom}),els.size);
 go(D+'\\src');await until(()=>L.some(f=>f.n=='a.png'));ok('Tree theo thư mục',$('#tree .on')?.dataset.p.toLowerCase()==(D+'\\src').toLowerCase(),$('#tree .on')?.dataset.p);
 ok('thumbnail png',await until(()=>{const i=els.get(D+'\\src\\a.png')?.querySelector('img.t');return i&&i.naturalWidth>0}));
 const pick1=n=>{const f=L.find(f=>f.n==n);sel=new Set([f.p]);focus=anchor=f.p;paint()};
 pick1('a.png');ok('quick view ảnh',await until(()=>$('#quick .cv>img')?.naturalWidth==640),$('#quick .cv>img')?.naturalWidth);await S(150);ok('kích thước ảnh',!$('#quick .dim').hidden,$('#quick .dim').textContent);await shot('s2-folder');
 pick1('note.txt');ok('quick view chữ',await until(()=>$('#quick pre')?.textContent.includes('xin chào')));
 pick1('doc.pdf');ok('quick view pdf',await until(()=>$('#quick .pg')?.textContent=='1 / 2'&&$('#quick .cv>img').naturalWidth>100),$('#quick .pg')?.textContent);$('#quick [data-a=n]').click();ok('lật trang pdf',await until(()=>$('#quick .pg').textContent=='2 / 2'));await S(300);await shot('s3-pdf');
 pick1('pic.psd');ok('quick view psd',await until(()=>$('#quick .cv>img')?.naturalWidth==64),$('#quick .cv>img')?.naturalWidth);
 // tạo, đổi tên
 key('n',{ctrlKey:true,shiftKey:true});ok('thư mục mới + ô đổi tên',await until(()=>$('#rn')));$('#rn').value='Thư mục thử';key('Enter');ok('đổi tên',await until(()=>L.some(f=>f.n=='Thư mục thử')));
 pick1('a.png');key('F2');await S(50);$('#rn').value='b.png';key('Enter');ok('trùng tên bị chặn',await until(()=>$('.toast')?.textContent.includes('Đã có')),$('.toast')?.textContent);await S(200);ok('file cũ còn nguyên',L.some(f=>f.n=='a.png')&&L.some(f=>f.n=='b.png'));
 // copy / trùng tên / move (gọi thẳng, không đụng clipboard của bạn)
 const S1=D+'\\src',D1=D+'\\dst',names=async p=>(await call('list',{path:p,hidden:true})).map(r=>r[0]).sort();
 const idle=async()=>{await S(300);return until(()=>jobs.length&&!jobs.some(live),90000)};const mark=m=>call('log',{text:'T '+m});
 await xfer([S1+'\\a.png',S1+'\\sub'],D1,false);await idle();let n=await names(D1);ok('copy file + thư mục',n.includes('a.png')&&n.includes('sub')&&(await names(D1+'\\sub')).length==2,n);
 let p=xfer([S1+'\\a.png'],D1,false);await until(()=>$('.ov'));ok('hỏi khi trùng tên',!!$('.ov'));await shot('s4-clash');$('[data-c=both]').click();await p;await S(100);await idle();n=await names(D1);ok('giữ cả hai',n.includes('a - Copy.png'),n);
 p=xfer([S1+'\\note.txt'],D1,true);await p;await S(100);await idle();ok('move',(await names(D1)).includes('note.txt')&&!(await names(S1)).includes('note.txt'));
 p=xfer([D1+'\\note.txt'],S1,true);await p;await S(100);await idle();
 await xfer([S1],S1+'\\sub',false);ok('chặn chép vào chính nó',$('.toast').textContent.includes('chính nó'));
 t=performance.now();await xfer([D+'\\many'],D1,false);await idle();ok('copy 5000 file nhỏ',(await names(D1+'\\many')).length==5000,Math.round(performance.now()-t)+' ms');
 await call('mkdir',{path:D1}).then(n=>call('rename',{path:D1+'\\'+n,name:'ex'}));R.push('INFO Explorer copy 5000 file nhỏ: '+await call('testExplorer',{paths:[D+'\\many'],dest:D1+'\\ex'})+' ms');
 t=performance.now();await xfer([D+'\\big.bin'],D1,false);await until(()=>jobs.some(j=>j.state=='run'&&j.done>0),5000);const j=jobs.find(j=>j.state=='run');if(j){call('jobAct',{job:j.id,act:'pause'});await S(400);const a=jobs.find(x=>x.id==j.id).done;await S(500);ok('tạm dừng copy',jobs.find(x=>x.id==j.id).done==a);$('#job').click();await S(100);await shot('s5-job');$('#job').click();call('jobAct',{job:j.id,act:'cancel'});await idle();await S(200);ok('hủy copy, không để lại file dở',!(await names(D1)).includes('big.bin'))}else ok('bắt được lúc đang copy',false);
 t=performance.now();await xfer([D+'\\big.bin'],D1,false);await S(50);await idle();ok('copy 1 GB',(await names(D1)).includes('big.bin'),Math.round(performance.now()-t)+' ms');
 mark('del');
 go(D1);await until(()=>L.some(f=>f.n=='a - Copy.png'));pick1('a - Copy.png');await del();ok('xóa',!(await names(D1)).includes('a - Copy.png'));
 mark('watch');
 await call('mkdir',{path:D1});ok('tự thấy thay đổi',await until(()=>L.some(f=>f.n=='New folder')));
 mark('tab');
 addTab('');addTab(S1);ok('3 tab',tabs.length==3);const c0=tabs.length;key('w',{ctrlKey:true});ok('đóng tab',tabs.length==c0-1);key('t',{ctrlKey:true,shiftKey:true});ok('mở lại tab',tabs.length==c0&&act.path==S1);
 on.tabOver({tab:{path:'C:\\'},x:300});ok('ô chờ gộp tab',!!$('.tab.ghost'));on.tabOver({});on.adopt({tab:{path:D1,b:[],f:[]},x:300});ok('gộp tab',tabs.length==c0+1&&!$('.ghost'));
 mark('menu');
 await S(600);const e=[...els.values()].find(e=>!e._f.d);e.dispatchEvent(new MouseEvent('contextmenu',{bubbles:true,clientX:500,clientY:400}));ok('menu chuột phải',$('.menu')?.children.length>6);await shot('s6-menu');noMenu();
 custom();await S(350);ok('tùy biến menu',document.querySelectorAll('.sort .row').length>=11);await shot('s7-custom');$('.ov')._off();settings();await S(350);await shot('s8-set');$('.ov')._off();keys();await S(350);await shot('s9-keys');$('.ov')._off();
 star(S1);ok('ghim',ui.marks.some(m=>m.p==S1));star(S1);
 // cỡ thumbnail
 for(const v of[0,20,100]){$('#size').value=v;setSize();await S(400);await shot('z'+v)}$('#size').value=60;setSize();
 $('#theme').click();await S(300);ok('giao diện sáng',light());await shot('s10-light');$('#theme').click();await S(100);
 // chặn tắt máy
 await call('set',{key:'guardDir',value:'E:\\Software\\0_Own_Software\\M Stack'});let g=await call('testGuard');ok('chặn tắt máy khi có code chưa đẩy',g.blocked,JSON.stringify(g));await call('set',{key:'guardDir',value:''});g=await call('testGuard');ok('không có gì thì cho tắt',!g.blocked,JSON.stringify(g));
 // các cỡ cửa sổ, 14 tab
 while(tabs.length<14)addTab(S1);await S(400);
 for(const[w,h]of[[1920,1040],[1024,700],[820,600],[640,420]]){await call('testSize',{w,h});await S(350);const bad=[...document.querySelectorAll('.top button,.nav button,.foot button,.search,.addr,.credit,.sz')].filter(e=>e.offsetParent).filter(e=>{const r=e.getBoundingClientRect();if(!r.width)return true;if(r.left<0||r.right>innerWidth+.5||r.bottom>innerHeight+.5)return true;if(e.closest('.addr')&&!e.classList.contains('addr'))return false;const c=document.elementFromPoint(r.left+r.width/2,r.top+r.height/2);return !(c&&(e.contains(c)||c.contains(e)))});ok(`nút đủ chỗ ${w}x${h}`,!bad.length&&document.documentElement.scrollWidth<=innerWidth,bad.map(e=>e.id||e.className).join(','));await shot('w'+w)}
 await call('testSize',{w:1440,h:860});
 // tìm kiếm
 for(const q of['png','gem','a.png']){$('#q').value=q;$('#q').dispatchEvent(new Event('input'));await S(700);ok('tìm "'+q+'"',L.length>0,stats)}await shot('s11-search');key('Escape');
 ok('không tràn ngang',document.documentElement.scrollWidth<=innerWidth,document.documentElement.scrollWidth+'/'+innerWidth);
}catch(x){ok('EXCEPTION '+(x.stack||x),false)}
ok('không lỗi JS',!errs.length,errs.join(' | '));await call('testDone',{text:R.join('\n')});})();
