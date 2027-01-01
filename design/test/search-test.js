(async()=>{const R=[],S=ms=>new Promise(r=>setTimeout(r,ms)),ok=(n,v,x)=>R.push((v?'PASS ':'FAIL ')+n+'  ['+x+']'),D='@@DIR@@',B=D+'\\box';
const errs=[];addEventListener('error',e=>e.message&&errs.push(e.message));addEventListener('unhandledrejection',e=>errs.push(String(e.reason?.stack||e.reason)));
const find=async(under,q='zzqa',only=true,hidden=false)=>{const r=await call('search',{q,under,only,hidden});return{...r,n:r.hits.map(h=>h[0].slice(D.length+1)).sort().join(' | ')}};
const A='box\\nhanh\\chau\\ZZQA ba.txt | box\\nhanh\\zzqa hai.txt | box\\zzqa mot.txt';
const H=D+'\\an',T1='an\\zzqh thuong.txt',T2='an\\giau\\zzqh trong.txt | an\\zzqh an.txt | an\\zzqh thuong.txt';
const anHien=async w=>{let r=await find(H,'zzqh');ok(w+': tắt hiện file ẩn thì không ra file ẩn',r.n==T1&&r.total==1,r.n);r=await find(H,'zzqh',true,true);ok(w+': bật thì ra, trừ file hệ thống',r.n==T2,r.n);r=await find(H+'\\giau','zzqh');ok(w+': đang mở thư mục ẩn thì vẫn tìm được bên trong',r.total==1,r.n)};
const type=async v=>{const q=$('#q');q.value=v;q.dispatchEvent(new Event('input'));const t=performance.now();while(performance.now()-t<25000){await S(50);if(stats&&$('#cnt').textContent.startsWith(stats))break}const ms=Math.round(performance.now()-t);if(ms>1000)R.push('INFO gõ "'+v+'" chờ '+ms+' ms, '+(stats||'KHÔNG CÓ KẾT QUẢ')+' | '+$('#cnt').textContent+' | '+($('.toast')?.textContent||''))};
try{
 await S(500);ui.scope='here';
 let r=await find(B);ok('tìm trong thư mục, danh mục chưa xong',r.n==A,r.n);
 await anHien('đọc thẳng trên ổ');
 go(B);await S(600);ok('ô tìm ghi tên thư mục',$('#q').placeholder=='Search box'&&$('#sc').textContent=='This folder',$('#q').placeholder);
 stats='';await type('zzqa');ok('giao diện: 3 kết quả',L.length==3&&L[0].n=='zzqa mot.txt',stats);
 clearQ();go('');await S(500);ok('This PC tìm trên mọi ổ',!inHere()&&$('#sc').hidden,$('#q').placeholder);
 let t=performance.now(),st;do{await S(1000);st=(await find('','zzqa',false)).state}while(st!='ready'&&performance.now()-t<30000);ok('danh mục ổ đĩa xong',st=='ready',Math.round((performance.now()-t)/1000)+' s');
 r=await find(B);ok('tìm trong thư mục, dùng danh mục',r.n==A,r.n);R.push('INFO tìm trong thư mục '+r.ms.toFixed(1)+' ms');
 r=await find(B+'\\nhanh');ok('thư mục con',r.n=='box\\nhanh\\chau\\ZZQA ba.txt | box\\nhanh\\zzqa hai.txt',r.n);
 r=await find(D);ok('cả ổ đĩa',r.total>=5,r.total);
 r=await find('','zzqa',false);ok('mọi ổ',r.total>=5,r.total);R.push('INFO mọi ổ '+r.ms.toFixed(1)+' ms');
 await anHien('dùng danh mục');r=await find('','zzqh',false);ok('mọi ổ: tắt thì không ra file ẩn',r.n==T1&&r.total==1,r.n);r=await find('','zzqh',false,true);ok('mọi ổ: bật thì ra',r.n==T2,r.n);
 await call('rename',{path:H+'\\zzqh an.txt',name:'zzqh an2.txt'});await S(1200);r=await find(H,'zzqh');ok('file ẩn vừa đổi tên',r.n==T1,r.n);r=await find('','zzqh',false);ok('file ẩn vừa đổi tên, mọi ổ',r.n==T1,r.n);
 const n=await call('mkdir',{path:B+'\\nhanh'});await call('rename',{path:B+'\\nhanh\\'+n,name:'zzqa moi'});await S(1500);
 r=await find(B);ok('thấy thư mục vừa tạo',r.n.includes('box\\nhanh\\zzqa moi')&&r.total==4,r.n);
 await call('rename',{path:B+'\\nhanh',name:'doi'});await S(2000);
 r=await find(B);ok('đổi tên thư mục cha',r.n=='box\\doi\\chau\\ZZQA ba.txt | box\\doi\\zzqa hai.txt | box\\doi\\zzqa moi | box\\zzqa mot.txt',r.n);
 r=await find(B+'\\doi');ok('tìm trong thư mục vừa đổi tên',r.total==3,r.n);
 await call('rename',{path:B+'\\doi',name:'nhanh'});await S(1500);r=await find(B);ok('đổi tên về như cũ',r.total==4&&!r.n.includes('doi'),r.n);r=await find('','zzqa',false);ok('mọi ổ sau khi đổi tên',r.total==6&&!r.n.includes('doi'),r.n);
 await call('del',{paths:[B+'\\nhanh'],forever:false});await S(1500);r=await find(B);ok('xóa thư mục',r.n=='box\\zzqa mot.txt',r.n);
 go(B);await S(500);stats='';await type('khongcodau');ok('không có: gợi ý tìm mọi ổ',!!$('#sa'),$('.empty')?.textContent);stats='';$('#sa')?.click();for(let i=0;i<200&&!stats;i++)await S(50);ok('bấm sang mọi ổ',!inHere()&&$('#sc').textContent=='All drives',stats);
}catch(e){R.push('EXCEPTION '+e.stack)}
ok('không lỗi JS',!errs.length,errs.join(' | '));await call('testDone',{text:R.join('\n')})})()
