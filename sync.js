(async()=>{
 if(location.origin!=='https://aacc.instructure.com'||window!==top)return;
 async function get(path){
  const r=await fetch('/api/v1/'+path,{headers:{Accept:'application/json'},redirect:'error',signal:AbortSignal.timeout(15000)});
  if(!r.ok)throw Error();
  return JSON.parse((await r.text()).replace(/^while\(1\);/,''));
 }
 try{
  const user=await get('users/self/profile');
  if(!user.id) return;
  const [courses,todo]=await Promise.all([
   get('courses?enrollment_state=active&include[]=total_scores&per_page=100').catch(()=>null),
   get('users/self/todo?per_page=100').catch(()=>null)
  ]);
  chrome.webview.postMessage({kero:true,name:user.short_name||user.name,
   courses:courses?.filter(c=>c.name).map(c=>({id:c.id,name:c.name,code:c.course_code,score:c.enrollments?.find(e=>e.type==='student')?.computed_current_score}))??null,
   tasks:todo?.filter(t=>t.assignment).map(({assignment:a})=>({id:a.id,c:a.course_id,title:a.name,date:a.due_at}))??null
  });
 }catch{if(document.querySelector('#global_nav_profile_link'))alert('暂时无法读取 Canvas，请稍后点击「同步课程」。')}
})()
