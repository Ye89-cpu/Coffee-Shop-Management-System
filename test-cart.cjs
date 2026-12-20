const assert = require("node:assert/strict");
class Element {
    constructor(){this.dataset={}; this.events={};}
    addEventListener(k,f){(this.events[k]??=[]).push(f);}
    querySelectorAll(key){return this[key]||[];}
    querySelector(key){return this[key];}
    checkValidity(){return true;}
    matches(){return true;}
}
global.HTMLElement=Element;
global.HTMLInputElement=class extends Element {};
global.HTMLFormElement=class extends Element {};
global.HTMLButtonElement=class extends Element {};
const form=new HTMLFormElement();
const nodes={customerCart:form};
for(const name of ["reviewOrderButton","placeOrderButton","backToMenuButton"])
    nodes[name]=new HTMLButtonElement();
global.document={getElementById:id=>nodes[id]??=new Element()};
global.window={location:{search:""},addEventListener(k,f){this[k]=f;},clearTimeout(){},setTimeout(){}};
const option=(label,fee)=>({dataset:{label,fee}});
const card=new Element(), qty=new HTMLInputElement();
qty.value="0";
qty.dataset={menuId:"1",menuName:"Iced Latte"};
card[".quantity-input"]=qty;
card["[data-quoted]"]=new Element();
card[".menu-price"]=new Element();
const select={closest:()=>card,selectedOptions:[option("Large","4500.00")]};
form["[data-size]"]=[select];
form[".quantity-input"]=[qty];
card["[data-extra]:checked"]=[option("Extra milk","500")];
let calls=0, posted, status=200;
class Fields extends URLSearchParams {
    constructor(source){
        super();
        this.append("Token","test-table");
        this.append("RequestId","request");
        this.append("__RequestVerificationToken","proof");
        this.append("Lines[0].Quantity","0");
        this.append("Lines[0].MenuId","1");
        this.append("Lines[7].Quantity",qty.value);
        this.append("Lines[7].MenuId","6");
        this.append("Lines[7].DisplayedUnitPrice","4000.00");
        if (withExtras) {
            this.append("Lines[7].ExtraIds","11");
            this.append("Lines[7].ExtraIds","12");
        }
        source.events.formdata[0]({formData:this});
    }
}
let withExtras=false;
form.onformdata=null;
global.FormData=Fields;
global.fetch=async(url,options)=>{
    calls++;
    posted=options;
    return {status,ok:status===200,json:async()=>({canOrder:true,message:"Stock confirmed"})};
};
form.dataset.checkUrl="/CustomerMenu/Check";
require("./YncCafe/wwwroot/js/customer-order.js");
nodes.reviewPanel.hidden=true;
window.pageshow({persisted:false});
assert.equal(calls,0);
assert.equal(nodes.reviewOrderButton.disabled,true);
qty.value="1";
window.pageshow({persisted:true});
assert.equal(calls,1);
console.log("Passed: no initial empty cart requests, one restored selection check");
function tick(){return new Promise(resolve=>setImmediate(resolve));}
(async()=>{
await tick();
assert.equal(nodes.reviewOrderButton.disabled,false);
assert.equal(posted.body.get("Lines[0].MenuId"),"6");
assert.equal(posted.body.get("Lines[0].Quantity"),"1");
assert.equal(posted.body.get("Lines[0].DisplayedUnitPrice"),"4000.00");
assert.equal(posted.body.has("Lines[7].MenuId"),false);
assert.equal(posted.headers.RequestVerificationToken,"proof");
assert.equal(posted.body.get("Token"),"test-table");
status=400;
nodes.retryStock.events.click[0]();
await tick();
assert.match(nodes.cartStatus.textContent,/400/);
assert.equal(nodes.reviewOrderButton.disabled,true);
assert.equal(nodes.retryStock.hidden,false);
status=503;
nodes.retryStock.events.click[0]();
await tick();
assert.match(nodes.cartStatus.textContent,/503/);
status=200;
withExtras=true;
qty.value="2";
nodes.retryStock.events.click[0]();
await tick();
assert.deepEqual(posted.body.getAll("Lines[0].ExtraIds"),["11","12"]);
assert.equal(nodes.reviewOrderButton.disabled,false);
console.log("Passed: selected fields, skipped rows, CSRF header, HTTP 400 and 503, retry and repeated extras");
assert.equal(qty.dataset.price,"5000.00");
assert.equal(qty.dataset.menuName,"Iced Latte · Large + Extra milk");
assert.equal(nodes.cartTotal.textContent,(10000).toLocaleString(undefined,{minimumFractionDigits:0})+" MMK");
function change(){form.events.change[0]({target:qty});}
card["[data-extra]:checked"].push(option("Syrup","700.25"));
change();
assert.equal(card["[data-quoted]"].value,"5700.25");
card["[data-extra]:checked"]=[];
select.selectedOptions=[option("Standard","3500")];
change();
assert.equal(qty.dataset.price,"3500.00");
assert.equal(qty.dataset.menuName,"Iced Latte · Standard");
assert.equal(nodes.reviewOrderButton.disabled,true);
console.log("Passed: standard, size, multiple extras, label, quantity total and recheck");
})().catch(error=>{console.error(error);process.exitCode=1;});
