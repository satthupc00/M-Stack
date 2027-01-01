(async()=>{const R=[],S=ms=>new Promise(r=>setTimeout(r,ms)),ok=(n,v,x)=>R.push((v?'PASS ':'FAIL ')+n+'  ['+x+']'),D='@@DIR@@',B=D+'\\box';
const errs=[];addEventListener('error',e=>e.message&&errs.push(e.message));addEventListener('unhandledrejection',e=>errs.push(String(e.reason?.stack||e.reason)));
const find=async(under,q='zzqa',only=true)=>{const r=await call('search',{q,under,only});return{...r,n:r.hits.map(h=>h[0].slice(D.length+1)).sort().join(' | ')}};
const A='box\\con\\chau\\ZZQA ba.txt | box\\con\\zzqa hai.txt | box\\zzqa mot.txt';
const type=async v=>{const q=$('#q');q.value=v;q.dispatchEvent(new Event('input'));for(let i=0;i<100;i++){await S(50);if(stats&&$('#cnt').textContent.startsWith(stats))return}};
try{
 let r=await find(B);ok('tìm trong thư mục, danh mục chưa xong',r.n==A,r.n);
 go(B);await S(600);ok('ô tìm ghi tên thư mục',$('#q').placeholder=='Tìm trong box'&&$('#sc').textContent=='Thư mục này',$('#q').placeholder);
 stats='';await type('zzqa');ok('giao diện: 3 kết quả',L.length==3&&L[0].n=='zzqa mot.txt',stats);
 clearQ();go('');await S(500);ok('This PC tìm trên mọi ổ',!inHere()&&$('#sc').hidden,$('#q').placeholder);
 let t=performance.now(),st;do{await S(1000);st=(await find('','zzqa',false)).state}while(st!='ready'&&performance.now()-t<180000);ok('danh mục ổ đĩa xong',st=='ready',Math.round((performance.now()-t)/1000)+' s');
 r=await find(B);ok('tìm trong thư mục, dùng danh mục',r.n==A,r.n);R.push('INFO tìm trong thư mục '+r.ms.toFixed(1)+' ms');
 r=await find(B+'\\con');ok('thư mục con',r.n=='box\\con\\chau\\ZZQA ba.txt | box\\con\\zzqa hai.txt',r.n);
 r=await find(D.slice(0,3));ok('cả ổ đĩa',r.total>=5,r.total);
 r=await find('','zzqa',false);ok('mọi ổ',r.total>=5,r.total);R.push('INFO mọi ổ '+r.ms.toFixed(1)+' ms');
 const n=await call('mkdir',{path:B+'\\con'});await call('rename',{path:B+'\\con\\'+n,name:'zzqa moi'});await S(1500);
 r=await find(B);ok('thấy thư mục vừa tạo',r.n.includes('box\\con\\zzqa moi')&&r.total==4,r.n);
 await call('rename',{path:B+'\\con',name:'doi'});await S(2000);
 r=await find(B);ok('đổi tên thư mục cha',r.n=='box\\doi\\chau\\ZZQA ba.txt | box\\doi\\zzqa hai.txt | box\\doi\\zzqa moi | box\\zzqa mot.txt',r.n);
 r=await find(B+'\\doi');ok('tìm trong thư mục vừa đổi tên',r.total==3,r.n);
 go(B+'\\doi');await S(500);stats='';await type('khongcodau');ok('không có: gợi ý tìm mọi ổ',!!$('#sa'),$('.empty')?.textContent);stats='';$('#sa')?.click();await S(800);ok('bấm sang mọi ổ',!inHere()&&$('#sc').textContent=='Mọi ổ',stats);
}catch(e){R.push('EXCEPTION '+e.stack)}
ok('không lỗi JS',!errs.length,errs.join(' | '));await call('testDone',{text:R.join('\n')})})()
