(async()=>{const g=await call('testGuard');await new Promise(r=>setTimeout(r,300));await call('testDone',{text:JSON.stringify(g)+' | '+$('#dev').textContent})})()
