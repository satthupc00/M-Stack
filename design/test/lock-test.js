(async()=>{const R=[],S=ms=>new Promise(r=>setTimeout(r,ms)),ok=(n,v,x)=>R.push((v?'PASS ':'FAIL ')+n+(x!=null?'  ['+x+']':'')),shot=n=>call('testShot',{name:n});
const until=async(f,ms=8000)=>{const t=performance.now();while(!f()){if(performance.now()-t>ms)return false;await S(20)}return Math.round(performance.now()-t)||1};
const key=(k,o={})=>(document.activeElement||document.body).dispatchEvent(new KeyboardEvent('keydown',{key:k,bubbles:true,cancelable:true,...o}));
const errs=[];addEventListener('error',e=>e.message&&errs.push(e.message));addEventListener('unhandledrejection',e=>errs.push(String(e.reason?.stack||e.reason)));
const D='E:\\Software\\0_Own_Software\\M Stack\\test-out\\data-set';
/* file đang bị app khác giữ: đổi tên, xóa, chuyển app, tắt app chạy ngầm */
const F=D+'\\src',row=()=>$('.lk')?.innerText.replace(/\n+/g,' / ')||'',has=async p=>!!(await call('stat',{paths:[p]}))[0],pids=[],lock=async(p,w)=>{const i=await call('testLock',{path:p,window:w});pids.push(i);return i},ren=async(n,v)=>{const f=L.find(f=>f.n==n);sel=new Set([f.p]);focus=anchor=f.p;paint();rename();await S(150);$('#rn').value=v;const e=new KeyboardEvent('keydown',{key:'Enter',bubbles:true,cancelable:true});$('#rn').dispatchEvent(e)};
try{
 await S(500);go(F);await until(()=>L.some(f=>f.n=='a.png'));
 // app có cửa sổ: chuyển qua, tắt app thì tự đổi tên
 let pid=await lock(F+'\\a.png',true);await S(1500);await ren('a.png','moi.png');ok('đổi tên: hiện bảng báo app đang giữ',await until(()=>$('.lk .row'),9000),row());await S(400);ok('có tên app và nút chuyển qua app',!!$('[data-go]')&&!$('[data-end]')&&row().includes('PowerShell')&&row().includes('Lock test'),row());await shot('k-window');
 ok('chuyển qua app đó',await call('lockGo',{paths:[F+'\\a.png'],pid}));await S(1500);ok('chưa nhả thì chưa đổi',!!$('.lk')&&await has(F+'\\a.png'));
 await call('testKill',{pid});ok('nhả ra thì tự đổi tên',await until(()=>!$('.ov')&&L.some(f=>f.n=='moi.png'),9000)&&!await has(F+'\\a.png'),L.map(f=>f.n));
 await undo();await until(()=>L.some(f=>f.n=='a.png'));ok('hoàn tác đổi tên',await has(F+'\\a.png'));
 // app chạy ngầm, không cửa sổ: phải bấm 2 lần mới tắt
 pid=await lock(F+'\\a.png',false);await ren('a.png','ngam.png');await until(()=>$('.lk .row'),9000);await S(400);ok('app chạy ngầm có nút End app',!!$('[data-end]')&&!$('[data-go]'),row());await shot('k-hidden');$('[data-end]').click();await S(1500);ok('bấm lần đầu chỉ hỏi lại',!!$('[data-end]._')||$('[data-end]')?.textContent.includes('Unsaved'),$('[data-end]')?.textContent);$('[data-end]').click();ok('tắt app rồi tự đổi tên',await until(()=>!$('.ov')&&L.some(f=>f.n=='ngam.png'),9000),$('.toast')?.textContent);
 // tên mới phải hiện ngay, không đợi ổ đĩa
 {const nm=p=>els.get(p)?.querySelector('.tx')?.textContent,enter=async v=>{await S(150);$('#rn').value=v;const t=performance.now();$('#rn').dispatchEvent(new KeyboardEvent('keydown',{key:'Enter',bubbles:true,cancelable:true}));await until(()=>nm(F+'\\'+v)==v);return Math.round(performance.now()-t)};
  const pl=await lock(F+'\\hero.json',false);sel=new Set([F+'\\hero.json']);focus=anchor=F+'\\hero.json';paint();rename();let ms=await enter('cham.json');ok('ổ đĩa / file đang bận vẫn hiện tên mới ngay',ms<100,ms+' ms');await until(()=>$('.lk .row'),9000);ok('không đổi được thì trả lại tên cũ',nm(F+'\\hero.json')=='hero.json'&&!els.has(F+'\\cham.json'));$('.ov').click();await call('testKill',{pid:pl});await S(300);
  let t=performance.now();newFolder();await until(()=>$('#rn'));const t1=Math.round(performance.now()-t);ms=await enter('Folder moi');await until(()=>!saving);await S(700);ok('tạo folder + đặt tên',t1<500&&ms<100&&await has(F+'\\Folder moi')&&L.filter(f=>f.n=='Folder moi').length==1&&!L.some(f=>f.n.startsWith('New folder'))&&sel.has(F+'\\Folder moi'),'ô gõ tên sau '+t1+' ms, tên mới sau '+ms+' ms');
  rename();ms=await enter('Aaa');await until(()=>!saving);await S(700);ok('đổi tên: xếp lại đúng chỗ, vẫn được chọn',L[0].n=='Aaa'&&sel.has(F+'\\Aaa')&&els.has(F+'\\Aaa'),ms+' ms');
  await undo();await S(400);await undo();await S(600);await undo();await S(900);ok('hoàn tác tới khi bỏ folder',!await has(F+'\\Aaa')&&!await has(F+'\\Folder moi'),L.map(f=>f.n)+' | '+$('.toast')?.textContent)}
 // hủy thì không làm gì
 pid=await lock(F+'\\b.png',false);await ren('b.png','huy.png');await until(()=>$('.lk .row'),9000);$('.ov').click();await S(300);
 // xóa file đang bị giữ
 sel=new Set([F+'\\b.png']);paint();del();ok('xóa: cũng hiện bảng',await until(()=>$('.lk .row'),9000),$('.ov h2')?.textContent+' / '+$('.ov p')?.textContent);await S(300);$('.ov').click();
 // đổi tên thư mục có file đang mở bên trong
 const sf=(await call('list',{path:F+'\\sub',hidden:false}))[0][0],p2=await lock(F+'\\sub\\'+sf,false);await ren('sub','sub moi');ok('đổi tên thư mục có file đang mở',await until(()=>$('.lk .row'),9000)&&await has(F+'\\sub'),row());await call('testKill',{pid:p2});ok('thư mục tự đổi tên',await until(()=>!$('.ov')&&L.some(f=>f.n=='sub moi'),9000));
 await call('testKill',{pid});await S(2500);ok('đã hủy thì nhả ra cũng không tự làm',await has(F+'\\b.png')&&!await has(F+'\\huy.png'));
 await xfer([F+'\\hero.json'],D+'\\dst',false);ok('file thường vẫn như cũ',await until(()=>jobs.length&&!jobs.some(live)));await ren('note.txt','n2.txt');ok('đổi tên bình thường không hiện bảng',await until(()=>L.some(f=>f.n=='n2.txt'))&&!$('.ov'));
}catch(x){ok('EXCEPTION '+(x.stack||x),false)}
for(const p of pids)await call('testKill',{pid:p});
ok('không lỗi JS',!errs.length,errs.join(' | '));await call('testDone',{text:R.join('\n')});})();
