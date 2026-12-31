(() => {
 "use strict";
 const root=document.querySelector(".coffee-reports");
 if(!root) return;
 const q=s=>root.querySelector(s), all=s=>[...root.querySelectorAll(s)];
 const num=n=>n.toLocaleString("en-US",{maximumFractionDigits:2});
 const el=(type,cls="",txt="")=>{const e=document.createElement(type);e.className=cls;e.textContent=txt;return e};
 const from=q("#from"),to=q("#to");
 function validate(){
   const n=(to.valueAsNumber-from.valueAsNumber)/86400000;
   to.setCustomValidity(n<0?"Choose an end date on or after the start date.":n>365?"Select 366 days or fewer.":"");
 }
 [from,to].forEach(input=>input.addEventListener("input",validate));
 function panel(section){
   const table=section.querySelector(".table-responsive"), box=el("div","yg-graph");
   table.before(box);
   const more=el("button","yg-more d-print-none");
   more.type="button";
   table.before(more);
   function toggle(open){
     section.classList.toggle("yg-fold",!open);
     more.setAttribute("aria-expanded",String(open));
     more.textContent=open?"Hide details −":"Show details +";
   }
   more.onclick=()=>toggle(section.classList.contains("yg-fold"));
   toggle(false);
   return box;
 }
 function choices(box,labels,draw){
   const nav=el("div","yg-toggle");
   box.append(nav);
   labels.forEach((label,i)=>{
     const b=el("button","",label); b.type="button";
     b.onclick=()=>{
       for(const x of nav.children)x.setAttribute("aria-pressed",String(x===b));
       draw(i);
     };
     nav.append(b);
   });
   nav.firstChild.click();
 }
 const days=all("#dailyExport [data-row]").map(e=>e.dataset.row.split(",")).sort((a,b)=>a[0].localeCompare(b[0]));
 if(days.length){
   const box=panel(q("#daily")),plot=el("div","yg-plot"),read=el("output","yg-read");
   let mode=0, index=days.length-1, focus;
   const labels=["Net","Collected","Refunds"], colors=["#247057","#815134","#bc5039"];
   const date=(i,full=false)=>new Date(days[i][0]+"T00:00:00Z").toLocaleDateString("en-GB",{timeZone:"UTC",day:"numeric",month:"short",year:full?"numeric":undefined});
   plot.tabIndex=0;plot.setAttribute("role","slider");plot.setAttribute("aria-label","Daily amount, use left and right arrows to change day");
   plot.setAttribute("aria-valuemin","1");plot.setAttribute("aria-valuemax",String(days.length));
   function draw(){
     if(!plot.clientWidth)return;
     const w=plot.clientWidth, h=218, svg=document.createElementNS("http://www.w3.org/2000/svg","svg");
     svg.setAttribute("viewBox","0 0 "+w+" "+h);svg.setAttribute("aria-hidden","true");
     plot.replaceChildren(svg);
     function add(tag,attrs,text=""){
       const e=document.createElementNS(svg.namespaceURI,tag);
       for(const [k,v] of Object.entries(attrs))e.setAttribute(k,v);
       e.textContent=text;svg.append(e);return e;
     }
     const values=days.map(d=>+d[[3,1,2][mode]]);
     const max=Math.max(0,...values),min=Math.min(0,...values);
     const base=10**Math.floor(Math.log10((max-min||4)/4));
     const step=Math.max(.01,Math.ceil((max-min||4)/4/base)*base);
     const low=Math.floor(min/step)*step, high=max||min?Math.ceil(max/step)*step:4;
     const left=w<440?59:84,right=w-25;
     const x=i=>days.length===1?(left+right)/2:left+(right-left)*i/(days.length-1);
     const y=v=>181-(v-low)/(high-low)*165;
     const tick=new Intl.NumberFormat("en-US",{notation:"compact",maximumFractionDigits:2});
     for(let k=0;k<=Math.round((high-low)/step);k++){
       const v=low+step*k;
       add("line",{x1:left,x2:right,y1:y(v),y2:y(v),stroke:Math.abs(v)<1e-8?"#ae9987":"#ede8e2"});
       add("text",{x:left-8,y:y(v)+4,"text-anchor":"end"},tick.format(Math.abs(v)<1e-8?0:v));
     }
     const count=Math.min(days.length,Math.max(2,Math.floor((right-left)/72)+1));
     for(let n=0;n<count;n++){
       const i=Math.round(n*(days.length-1)/Math.max(1,count-1));
       add("text",{x:x(i),y:207,"text-anchor":"middle"},date(i));
     }
     const color=colors[mode], pts=values.map((v,i)=>x(i)+","+y(v)).join(" ");
     add("polygon",{points:x(0)+","+y(0)+" "+pts+" "+x(values.length-1)+","+y(0),fill:color,opacity:.09});
     add("polyline",{points:pts,stroke:color,"stroke-width":2.6,fill:"none","stroke-linejoin":"round"});
     if(days.length<=31)values.forEach((v,i)=>add("circle",{cx:x(i),cy:y(v),r:3,fill:color}));
     const guide=add("line",{y1:12,y2:182,stroke:color,"stroke-dasharray":"3 4"});
     const dot=add("circle",{r:5,fill:color,stroke:"white","stroke-width":2});
     focus=i=>{
       index=Math.max(0,Math.min(days.length-1,i));
       const px=x(index);guide.setAttribute("x1",px);guide.setAttribute("x2",px);
       dot.setAttribute("cx",px);dot.setAttribute("cy",y(values[index]));
       read.textContent=date(index,true)+" · "+labels[mode]+" "+num(values[index])+" MMK";
       plot.setAttribute("aria-valuenow",String(index+1));plot.setAttribute("aria-valuetext",read.textContent);
     };
     focus(index);
     plot.onpointerdown=plot.onpointermove=e=>focus(Math.round((e.clientX-plot.getBoundingClientRect().left-left)/(right-left)*(days.length-1)));
   }
   plot.onkeydown=e=>{
     const i={ArrowLeft:index-1,ArrowRight:index+1,Home:0,End:days.length-1}[e.key];
     if(typeof i==="number"){e.preventDefault();focus(i)}
   };
   choices(box,labels,i=>{mode=i;draw()});box.append(read,plot);draw();
   new ResizeObserver(draw).observe(plot);
   window.addEventListener("beforeprint",draw);
 }
 function bars(parent,rows,title,key,unit,limit=5){
   parent.replaceChildren();
   const sorted=[...rows].sort((a,b)=>+b[key]-a[key]).slice(0,limit);
   const peak=+sorted[0][key];
   for(const r of sorted){
     const v=+r[key],line=el("div","yg-line"),track=el("div","yg-track"),fill=el("div");
     fill.style.width=(peak>0?Math.max(0,v/peak*100):0)+"%";track.append(fill);
     line.append(el("span","",r[title]),el("b","",num(v)+" "+unit),track);parent.append(line);
   }
 }
 const data=s=>all(s).map(e=>e.dataset);
 const items=data("[data-item]");
 if(items.length){
   const box=panel(q("#popular")),list=el("div","yg-list");
   choices(box,["Units sold","Sales (MMK)"],i=>bars(list,items,"item",i?"sales":"units",i?"MMK":"units"));
   box.append(list);
 }
 const vendors=data("[data-vendor]");
 if(vendors.length)bars(panel(q("#supplier-purchases")),vendors,"vendor","cost","MMK");
 const methods=data("[data-method]"),total=methods.reduce((n,r)=>n+Number(r.gross),0);
 if(total>0){
   const box=panel(q("#yg-method").closest("section")),ring=el("div","yg-ring"),key=el("div","yg-key");
   const colors=["#65412e","#cd914c","#247057","#a85548","#776783","#58758a"];
   let start=0;
   const segments=methods.map((r,i)=>{
     const pct=100*r.gross/total,c=colors[i%colors.length],row=el("div","yg-line");
     const label=el("span","",r.method);label.style.borderLeft="9px solid "+c;
     row.append(label,el("b","",num(pct)+"%"));key.append(row);
     const seg=c+" "+start+"% "+(start+pct)+"%";start+=pct;return seg;
   });
   ring.style.background="conic-gradient("+segments.join(",")+")";
   ring.append(el("b","","Collected"));
   const wrap=el("div","yg-mix");wrap.append(ring,key);box.append(wrap);
 }
 const stock=all("#stock [data-flags]");
 if(stock.length){
   const summary=el("div","yg-stock");
   for(const [flag,label] of [["low","Low stock"],["issue","Mismatch"]]){
     const n=stock.filter(r=>r.dataset.flags.split(" ").includes(flag)).length;
     const b=el("button","",label+" · "+n+" of "+stock.length);
     b.type="button";b.onclick=()=>{q("[data-stock] input").value="";q('[data-status="'+flag+'"]').click()};
     const bar=el("div","yg-track"),fill=el("div");fill.style.width=n/stock.length*100+"%";bar.append(fill);b.append(bar);summary.append(b);
   }
   q("[data-stock]").before(summary);
 }
})();
