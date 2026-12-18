const overview=document.querySelector('main'),page=$('page');
const paths=['/','/courses','/calendar','/grades','/conversations'];
let path='/',pending='',timer,historyStack=[];
const data=()=>demo?sample:live;
const dateText=d=>d?new Date(d).toLocaleString('zh-CN',{month:'short',day:'numeric',weekday:'short',hour:'2-digit',minute:'2-digit'}):'无截止日期';
function action(parent,title,click,style=''){
 const b=el(parent,'button',style,title);b.onclick=click;return b;
}
function original(parent,url,title='在 Canvas 中打开 ↗'){
 if(!demo)action(parent,title,()=>send(url),'plain');
}
function line(parent,title,note,click,tag){
 const row=el(parent,click?'button':'div','entry');
 const box=el(row,'div','detail');
 el(box,'b','',title);if(note)el(box,'small','',note);
 if(tag)el(row,'span','chip',tag);
 if(click){row.onclick=click;el(row,'span','arrow','›')}
 return row;
}
function showSkeleton(body,type){
 body.setAttribute('aria-busy','true');
 body.setAttribute('aria-label','正在读取');
 const shell=el(body,'div','skeleton');
 shell.setAttribute('aria-hidden','true');
 function bar(parent,cls,width){
  const node=el(parent,'i',cls);
  if(width)node.style.width=width+'%';
 }
 function paragraph(width){
  for(const w of [95,89,width])bar(shell,'sk-text',w);
 }
 if(type==='task'){
  bar(shell,'sk-heading',44);
  bar(shell,'sk-note',26);
  paragraph(67);paragraph(46);
  return;
 }
 const message=type==='news'||type==='thread';
 const widths=message?[24,32]:[38,52,29,44,34];
 widths.forEach((width,i)=>{
  if(type==='modules'&&(i===0||i===3))bar(shell,'sk-group');
  const row=el(shell,'div','entry'),box=el(row,'div','detail');
  bar(box,'',width);
  if(type!=='modules')bar(box,'sk-note',type==='inbox'?width+24:19);
  if(message)paragraph(i?56:73);
  else bar(row,'sk-chip');
 });
}
function go(next,back=false){
 if(!data()&&next!=='/')return send('sync');
 if(!back&&path!==next)historyStack.push(path);
 if(next==='/')historyStack=[];
 path=next;pending='';clearTimeout(timer);scrollTo(0,0);
 page.replaceChildren();page.hidden=next==='/';overview.hidden=!page.hidden;
 document.querySelectorAll('nav button').forEach((b,i)=>b.classList.toggle('active',i===(next==='/'?0:paths.findIndex((p,j)=>j&&next.startsWith(p)))));
 if(page.hidden)return;
 const [,area,id,kind,item]=next.split('/');
 const d=data(),courses=d.courses||[],course=courses.find(c=>c.id==id);
 const heading=el(page,'div','sheet');
 const tools=el(heading,'div','row');
 action(tools,'‹  返回',()=>go(historyStack.pop()||'/',true),'plain');
 const title={courses:'全部课程',calendar:'作业日历',grades:'成绩',conversations:'收件箱'}[area];
 el(heading,'span','tag',label+'   /   '+(demo?'示例数据':course?.code||'KERO'));
 el(heading,'h1','',course?.name||title);
 const body=el(page,'section','paper');
 const empty=t=>el(body,'div','empty',t);
 if(area==='courses'&&!id||area==='grades'){
  const grades=area==='grades';
  const rows=grades?courses.filter(c=>!isCampusResource(c)):courses;
  if(!rows.length)empty(d.courses?'暂无课程':'课程读取失败，请返回首页重新同步');
  for(const c of rows)line(body,c.name,c.code,()=>go('/courses/'+c.id),grades?(c.score==null?'暂无成绩':c.score+'%'):isCampusResource(c)?'校园资源':'课程');
  original(tools,next,'完整列表 ↗');return;
 }
 if(area==='calendar'){
  el(heading,'p','','按本地时间排列的待办作业 · 不含其他日程');
  original(tools,next,'完整日历 ↗');
  let last='';
  if(!d.tasks?.length)empty(d.tasks?'暂无待办作业':'待办读取失败，请返回首页重新同步');
  for(const a of d.tasks||[]){
   const day=a.date?new Date(a.date).toLocaleDateString('zh-CN',{dateStyle:'full'}):'未定日期';
   if(last!==day)el(body,'h2','group',last=day);
   line(body,a.title,courses.find(c=>c.id===a.c)?.name,()=>go('/courses/'+a.c+'/assignments/'+a.id),a.date?new Date(a.date).toLocaleTimeString('zh-CN',{hour:'2-digit',minute:'2-digit'}):null);
  }
  return;
 }
 const base='/courses/'+id;
 if(area==='courses'&&!item){
  const tabs=el(heading,'div','tabs');
  for(const [suffix,name] of [['','作业与成绩'],['/modules','学习模块'],['/announcements','公告']]){
   action(tabs,name,()=>go(base+suffix),next===base+suffix?'primary':'plain');
  }
  if(course?.score!=null)el(tabs,'span','chip','当前成绩 '+course.score+'%');
 }
 const key=area==='conversations'?(id?'thread:'+id:'inbox'):item?'task:'+id+':'+item:
  (kind==='modules'?'modules':kind==='announcements'?'news':'work')+':'+id;
 original(tools,next,item?'查看原文与提交 ↗':area==='conversations'?'撰写与回复 ↗':'完整页面 ↗');
 pending=key;
 if(demo)return showDetail(key,example(key));
 showSkeleton(body,key.split(':')[0]);
 timer=setTimeout(()=>showDetail(key,null),18000);
 send('read:'+key);
}
function showDetail(key,rows){
 if(key!==pending)return;
 clearTimeout(timer);pending='';
 const [type,id]=key.split(':'),body=page.querySelector('.paper');
 body.removeAttribute('aria-busy');
 body.removeAttribute('aria-label');
 body.replaceChildren();
 if(rows==null){
  el(body,'p','','暂时无法读取。请重试，或返回总览重新同步账号。');
  action(body,'重试',()=>go(path),'primary');return;
 }
 const mark=a=>a.score!=null?a.score+' / '+(a.points??'—'):a.status||(a.points!=null?a.points+' 分':'');
 if(type==='task'){
  el(body,'h2','',rows.title);
  el(body,'p','',[dateText(rows.date),mark(rows),rows.points!=null?'满分 '+rows.points:''].filter(Boolean).join('  ·  '));
  el(body,'div','copy',rows.description||'没有可显示的文字说明。');
  el(body,'small','','此处仅显示文字摘要。图片、附件、测验和提交请查看原文。');
  original(body,path,'查看原文与提交 ↗');return;
 }
 if(!rows.length)el(body,'div','empty','暂无可显示的内容');
 for(const a of rows){
  if(type==='work')line(body,a.title,dateText(a.date),()=>go('/courses/'+id+'/assignments/'+a.id),mark(a));
  if(type==='modules'){
   el(body,'h2','group',a.title);
   if(!a.items?.length)el(body,'small','','没有可显示的条目，请查看完整页面。');
   for(const m of a.items||[])line(body,m.title,'',m.assignment?()=>go('/courses/'+id+'/assignments/'+m.assignment):demo?null:()=>send('/courses/'+id+'/modules/items/'+Number(m.id)),m.assignment?'作业':'Canvas ↗');
  }
  if(type==='inbox')line(body,a.title,a.description,()=>go('/conversations/'+a.id),dateText(a.date));
  if(type==='thread'||type==='news'){
   line(body,a.title,dateText(a.date));el(body,'div','copy',a.description);
  }
 }
 if(rows.length>=50)el(body,'small','','这里只显示第一页，更多内容请打开完整页面。');
}
function example(key){
 const [type,id]=key.split(':');
 const a={...sample.tasks.find(t=>t.c==id)||sample.tasks[0],id:1,points:100,status:'未交',description:'完成练习，并在截止时间前上传你的解题过程。'};
 return {task:a,work:[a,{title:'Review',id:1,score:95,points:100}],modules:[{title:'Week 1',items:[{title:a.title,assignment:1}]}],
 news:[{title:'课程公告',description:'本周的学习材料已开放。',date:new Date()}],
 inbox:[{title:'课程提醒',description:'请查看本周学习材料。',id:1,date:new Date()}],thread:[{title:'课程助教',description:'请查看本周学习材料。',date:new Date()}]}[type];
}
