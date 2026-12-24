/* Photo studio: takes, retakes and keeps the photos of one Look. Unity renders every frame (Upload/WardrobePhotoStudio.cs)
   from the settings object below, so the live view, the photo and the pose tiles all come from the same code.
   The user's own pictures join the same album; only the user replaces or removes them. */
(function(global){
  "use strict";
  var DEFAULTS={saved:false,framing:"bust",camera:"",yaw:0,pitch:0,roll:0,panX:0,panY:0,zoom:1,fov:24,bg:"gradient",color:"#4B4C57",color2:"#17171B",bgImage:"",
    light:"soft",lightYaw:0,lightPower:1,pose:"stand",poseTime:0,hands:"",face:""};
  var SWATCHES=[["#4B4C57","#17171B"],["#F4F1EC","#C9C3BA"],["#FFC2D6","#B45C86"],["#BFD9FF","#4C6FA8"],["#C9F2DC","#3E8A6B"],["#FFE2A8","#D07A3F"],["#CDBBFF","#5B4796"],["#E5484D","#3A0D12"],["#101014","#000000"]];
  function clamp(v,a,b){return Math.max(a,Math.min(b,v));}
  function parse(json){var s=null;try{s=JSON.parse(json||"");}catch(_){}return Object.assign({},DEFAULTS,s||{});}

  function create(ctx){
    var T=ctx.T,esc=ctx.esc,icon=ctx.icon,dlg=ctx.dialog,st=null;
    function $(id){return document.getElementById(id);}

    /* ---------- Open, close ---------- */
    function open(id,options){
      close();
      st={id:id,d:null,s:null,mode:"live",file:"",replacing:"",tab:"pose",drag:"turn",busy:"",note:"",shot:null,tiles:new Map(),queue:[],tileBusy:false,saveTimer:0,crop:null,fresh:true,options:options||{},abort:new AbortController()};
      if(!dlg.open)dlg.showModal();
      dlg.innerHTML='<div class="ps-head"><h2 id="thumbHeading">'+esc(T("photoStudio"))+'</h2>'+ctx.lookLabel(id)+'<span class="grow"></span><button type="button" class="btn btn-ghost icon-btn sm" id="psClose" aria-label="'+esc(T("close"))+'">'+icon("i-x")+'</button></div><div class="loading ps-loading">'+ctx.spinner()+'<span>'+esc(T("loading"))+'</span></div>';
      $("psClose").onclick=function(){dlg.close();};
      var mine=st;
      // Changes still on their way to Unity belong in the picture.
      return ctx.settled().then(function(){return load(mine);}).then(function(){if(st===mine&&mine.d){build();requestShot();}});
    }
    function close(){
      if(!st)return;
      st.abort.abort();clearTimeout(st.shotTimer);clearTimeout(st.fineTimer);
      if(st.shot)URL.revokeObjectURL(st.shot);
      st.tiles.forEach(function(url){if(url)URL.revokeObjectURL(url);});
      if(st.watch)st.watch.disconnect();
      if(st.saveTimer){clearTimeout(st.saveTimer);saveCrop(st);}
      st=null;
    }
    // The event arrives late: the studio may already be open again for another look.
    dlg.addEventListener("close",function(){if(dlg.open)return;close();dlg.innerHTML="";ctx.closed();});
    dlg.addEventListener("click",function(e){if(e.target===dlg)dlg.close();});

    function load(mine){
      return ctx.api("/api/look_thumb?id="+encodeURIComponent(mine.id),{method:"GET"}).catch(function(e){return {ok:0,message:e.message};}).then(function(d){
        if(st!==mine)return;
        if(!d||!d.ok){
          var box=dlg.querySelector(".ps-loading");
          if(box){box.innerHTML='<span>'+esc(d&&d.message||T("loadError"))+'</span><button type="button" class="btn sm" id="psRetry">'+esc(T("retry"))+'</button>';$("psRetry").onclick=function(){open(mine.id,mine.options);};}
          return;
        }
        mine.d=d;if(!mine.s)mine.s=parse(d.studio&&d.studio.settings);
        if(mine.file&&!photo(mine.file)){mine.file="";mine.mode="live";}
        if(mine.replacing&&!photo(mine.replacing))mine.replacing="";
      });
    }
    function reload(){var mine=st;return load(mine).then(function(){if(st===mine){paint();return ctx.changed(mine.id);}});}
    function photo(file){return (st.d.photos||[]).find(function(p){return p.file===file;});}
    function photoUrl(file){return "/api/look_photo?file="+encodeURIComponent(file);}
    function wire(s){return encodeURIComponent(JSON.stringify(s));}

    /* ---------- Live view: one request at a time, always the newest settings ---------- */
    function shotUrl(s,width,fresh){return "/api/look_shot?id="+encodeURIComponent(st.id)+"&w="+width+(fresh?"&fresh=1":"")+"&s="+wire(s);}
    function fetchShot(s,width,fresh){
      return ctx.api(shotUrl(s,width,fresh),{method:"GET",binary:true,timeout:120000,signal:st.abort.signal}).then(function(r){
        if(r.ok)return r.blob();
        return r.text().then(function(text){var v=null;try{v=JSON.parse(text);}catch(_){}var e=new Error(v&&v.message||T("shotFailed"));e.status=r.status;if(v&&v.code)e.code=v.code;throw e;});
      });
    }
    function requestShot(fine){
      if(!st||!st.s)return;
      st.want=true;st.fine=!!fine;clearTimeout(st.fineTimer);clearTimeout(st.shotTimer);
      if(!st.shooting)shoot();
    }
    function shoot(){
      var mine=st,stage=$("psStage");if(!mine||!stage)return;
      mine.want=false;mine.shooting=true;
      var full=Math.round(stage.clientWidth*(global.devicePixelRatio||1)),fine=mine.fine||mine.s.framing==="camera",width=clamp(fine?full:Math.min(full,640),160,1200),fresh=mine.fresh;mine.fresh=false;
      if(!mine.shot||mine.s.framing==="camera")stage.classList.add("wait");
      fetchShot(mine.s,width,fresh).then(function(blob){
        if(st!==mine)return;
        var url=URL.createObjectURL(blob),img=new Image();img.src=url;
        return img.decode().catch(function(){}).then(function(){
          if(st!==mine){URL.revokeObjectURL(url);return;}
          var old=mine.shot;mine.shot=url;mine.error="";mine.tries=0;
          if(mine.mode==="live")showStage();
          if(old)URL.revokeObjectURL(old);
          // Sharp once the user pauses.
          if(!fine&&full>width)mine.fineTimer=setTimeout(function(){if(st===mine&&!mine.shooting)requestShot(true);},220);
        });
      }).catch(function(e){
        if(st!==mine||e.name==="AbortError")return;
        // A busy or reloading Unity: keep the last frame and try again.
        if(ctx.transient(e)&&(mine.tries=(mine.tries||0)+1)<12){mine.fresh=mine.fresh||fresh;mine.shotTimer=setTimeout(function(){if(st===mine)requestShot();},700);return;}
        mine.error=e.message;if(mine.mode==="live")showStage();
      }).finally(function(){
        if(st!==mine)return;
        mine.shooting=false;if($("psStage"))$("psStage").classList.remove("wait");
        if(mine.want)shoot();else pumpTiles();
      });
    }
    // Pose, expression and light tiles show this avatar in this look. They render while the live view is idle.
    function pumpTiles(){
      var mine=st;if(!mine||mine.tileBusy||mine.shooting||mine.want)return;
      var next;while((next=mine.queue.shift())&&!next.node.isConnected);
      if(!next)return;
      mine.tileBusy=true;
      fetchShot(next.s,160,false).then(function(blob){
        if(st!==mine)return;var url=URL.createObjectURL(blob);mine.tiles.set(next.key,url);
        dlg.querySelectorAll('[data-tile="'+CSS.escape(next.key)+'"]').forEach(function(n){setTile(n,url);});
      }).catch(function(e){if(st===mine&&e.name!=="AbortError")mine.tiles.delete(next.key);}).finally(function(){mine.tileBusy=false;if(st===mine)pumpTiles();});
    }
    function setTile(node,url){node.innerHTML='<img alt="" draggable="false" src="'+url+'">';}
    function tileFor(kind,value){
      var s=Object.assign({},DEFAULTS);
      if(kind==="pose"){s.pose=value;s.zoom=.66;s.panY=-.5;}
      else if(kind==="face"){s.face=value;s.framing="face";}
      else{s.light=value;s.framing="face";s.zoom=.8;}
      return s;
    }
    function watchTiles(root){
      if(st.watch)st.watch.disconnect();
      st.queue=[];
      var mine=st;
      st.watch=new IntersectionObserver(function(entries){entries.forEach(function(en){
        if(!en.isIntersecting||st!==mine)return;var node=en.target,key=node.dataset.tile;mine.watch.unobserve(node);
        var have=mine.tiles.get(key);if(have){setTile(node,have);return;}
        var at=key.indexOf(":");mine.queue.push({key:key,node:node,s:tileFor(key.slice(0,at),key.slice(at+1))});
      });pumpTiles();},{root:root,rootMargin:"120px"});
      root.querySelectorAll("[data-tile]").forEach(function(n){st.watch.observe(n);});
    }

    /* ---------- Frame of the dialog ---------- */
    function build(){
      dlg.innerHTML='<div class="ps-head"><h2 id="thumbHeading">'+esc(T("photoStudio"))+'</h2>'+ctx.lookLabel(st.id)+'<span class="grow"></span><button type="button" class="btn btn-ghost icon-btn sm" id="psClose" aria-label="'+esc(T("close"))+'">'+icon("i-x")+'</button></div>'+
        '<div class="ps-body"><div class="ps-left"><div class="ps-stage" id="psStage" tabindex="0"><div class="ps-view" id="psView"></div><div class="ps-flash" id="psFlash"></div></div>'+
        '<div class="ps-tools" id="psTools"></div><div class="ps-album" id="psAlbum" role="list" aria-label="'+esc(T("photos"))+'"></div></div>'+
        '<div class="ps-right" id="psRight"><div class="tabs ps-tabs" role="tablist" id="psTabs"></div><div class="ps-pane" id="psPane"></div><div class="ps-upload" id="psUpload"></div></div></div>'+
        '<div class="dlg-foot ps-foot" id="psFoot"></div><input type="file" id="psFile" accept="image/*" hidden><input type="file" id="psBgFile" accept="image/*" hidden>';
      $("psClose").onclick=function(){dlg.close();};
      $("psFile").onchange=function(){if(this.files&&this.files[0])addPicture(this.files[0]);this.value="";};
      $("psBgFile").onchange=function(){if(this.files&&this.files[0])addBackground(this.files[0]);this.value="";};
      wireStage();
      paint();
    }
    function paint(){
      if(!st||!$("psStage"))return;
      showStage();paintTools();paintAlbum();paintTabs();paintPane();paintUpload();paintFoot();
    }
    function live(){return st.mode==="live";}
    function shown(){return live()?null:photo(st.file);}

    /* ---------- Stage ---------- */
    function showStage(){
      var view=$("psView"),stage=$("psStage");if(!view)return;
      var p=shown();
      stage.classList.toggle("live",live()&&st.s.framing!=="camera");stage.classList.toggle("crop",!!(p&&p.own&&p.current));
      stage.setAttribute("aria-label",p?(p.own?T("yourPicture"):T("photo")):T("livePreview"));
      if(p){
        if(view._src!==p.file){
          view._src=p.file;view.innerHTML='<img class="crop" alt="" draggable="false" src="'+esc(photoUrl(p.file))+'">';
          var img=view.firstChild,place=function(){var c=ctx.placeCrop(img,{cx:p.cropX,cy:p.cropY,zoom:p.cropZoom});if(c)st&&(st.crop={cx:c.cx,cy:c.cy,zoom:c.zoom});img.classList.add("ready");};
          if(img.complete&&img.naturalWidth)place();else img.onload=place;
        }
        return;
      }
      if(st.error&&!st.shot){view._src="";view.innerHTML='<div class="ps-error"><span>'+esc(st.error)+'</span><button type="button" class="btn sm" id="psAgain">'+esc(T("retry"))+'</button></div>';$("psAgain").onclick=function(){st.error="";st.fresh=true;st.tries=0;requestShot();};return;}
      if(!st.shot){view._src="";view.innerHTML='<div class="ps-error">'+ctx.spinner()+'</div>';return;}
      if(view._src==="live"){view.firstChild.src=st.shot;return;}
      view._src="live";view.innerHTML='<img alt="" draggable="false" src="'+st.shot+'">';
    }
    function change(fields){Object.assign(st.s,fields);requestShot();}
    function wireStage(){
      var stage=$("psStage");
      stage.oncontextmenu=function(e){e.preventDefault();};
      stage.onpointerdown=function(e){
        if(e.target.closest("button")||e.button>2)return;
        var p=shown(),rect=stage.getBoundingClientRect(),from={x:e.clientX,y:e.clientY};
        if(p){
          var img=stage.querySelector("img.crop");if(!stage.classList.contains("crop")||!img||!img.naturalWidth||!st.crop)return;
          e.preventDefault();stage.setPointerCapture(e.pointerId);
          var c0=st.crop,win=ctx.cropWindow(img.naturalWidth,img.naturalHeight,c0.zoom,c0.cx,c0.cy);
          stage.onpointermove=function(m){setCrop({zoom:c0.zoom,cx:c0.cx-(m.clientX-from.x)/rect.width*win.u,cy:c0.cy-(m.clientY-from.y)/rect.height*win.v});};
        }else{
          if(!stage.classList.contains("live"))return;
          e.preventDefault();stage.focus({preventScroll:true});stage.setPointerCapture(e.pointerId);stage.classList.add("dragging");
          var s0=Object.assign({},st.s),pan=e.button!==0||e.shiftKey||st.drag==="move",half=rect.height/2;
          stage.onpointermove=function(m){
            var dx=m.clientX-from.x,dy=m.clientY-from.y;
            if(pan)change({panX:clamp(s0.panX-dx/half,-10,10),panY:clamp(s0.panY+dy/half,-10,10)});
            else change({yaw:s0.yaw+dx*.4,pitch:clamp(s0.pitch+dy*.3,-80,80)});
          };
        }
        stage.onpointerup=stage.onpointercancel=function(){stage.onpointermove=stage.onpointerup=stage.onpointercancel=null;stage.classList.remove("dragging");if(live()){if(st.tab==="camera")paintPane();}else saveCropSoon();};
      };
      stage.onwheel=function(e){
        e.preventDefault();
        if(stage.classList.contains("crop")&&st.crop){setCrop({cx:st.crop.cx,cy:st.crop.cy,zoom:clamp(st.crop.zoom*Math.exp(-e.deltaY*.0015),1,4)});saveCropSoon();return;}
        if(!stage.classList.contains("live"))return;
        change({zoom:clamp(st.s.zoom*Math.exp(-e.deltaY*.0015),.2,6)});syncSliders();
      };
      stage.ondblclick=function(e){if(stage.classList.contains("live")&&!e.target.closest("button"))resetView();};
      stage.onkeydown=function(e){
        if(!stage.classList.contains("live"))return;
        var k={ArrowLeft:[-1,0],ArrowRight:[1,0],ArrowUp:[0,-1],ArrowDown:[0,1]}[e.key];
        if(k){e.preventDefault();if(e.shiftKey||st.drag==="move")change({panX:st.s.panX-k[0]*.06,panY:st.s.panY+k[1]*.06});else change({yaw:st.s.yaw+k[0]*6,pitch:clamp(st.s.pitch+k[1]*4,-80,80)});syncSliders();}
        else if(e.key==="+"||e.key==="="||e.key==="-"){e.preventDefault();change({zoom:clamp(st.s.zoom*(e.key==="-"?.92:1.08),.2,6)});syncSliders();}
      };
      var over=0;
      dlg.ondragenter=function(e){if(hasFile(e)){over++;$("psStage").classList.add("drop");}};
      dlg.ondragleave=function(e){if(hasFile(e)&&--over<=0){over=0;$("psStage").classList.remove("drop");}};
      dlg.ondragover=function(e){if(hasFile(e))e.preventDefault();};
      dlg.ondrop=function(e){var f=e.dataTransfer&&e.dataTransfer.files&&e.dataTransfer.files[0];over=0;if(!f||!$("psStage"))return;e.preventDefault();$("psStage").classList.remove("drop");addPicture(f);};
    }
    function hasFile(e){return !!(st&&$("psStage")&&e.dataTransfer&&Array.from(e.dataTransfer.types||[]).indexOf("Files")>=0);}
    function resetView(){change({yaw:0,pitch:0,roll:0,panX:0,panY:0,zoom:1,fov:DEFAULTS.fov});if(st.tab==="camera")paintPane();}
    // Own pictures are cropped in the frame. Saved after a short pause.
    function setCrop(next){var img=$("psView").querySelector("img.crop"),c=img&&ctx.placeCrop(img,next);if(!c)return;st.crop={cx:c.cx,cy:c.cy,zoom:c.zoom};var z=$("psZoom");if(z)z.value=Math.min(4,c.zoom);}
    function saveCropSoon(){var mine=st;clearTimeout(mine.saveTimer);mine.saveTimer=setTimeout(function(){mine.saveTimer=0;saveCrop(mine);},350);}
    function saveCrop(mine){
      var p=mine.d&&(mine.d.photos||[]).find(function(x){return x.current;}),c=mine.crop;if(!p||!c||mine.file!==p.file)return;
      p.cropX=c.cx;p.cropY=c.cy;p.cropZoom=c.zoom;
      ctx.api("/api/look_thumb_set?id="+encodeURIComponent(mine.id)+"&cropX="+c.cx.toFixed(4)+"&cropY="+c.cy.toFixed(4)+"&cropZoom="+c.zoom.toFixed(3)).then(function(r){
        if(!r||!r.ok)throw new Error(r&&r.message||T("failed"));if(st===mine)paintAlbum();return ctx.changed(mine.id);}).catch(function(e){ctx.toast(e.message,"err");});
    }

    /* ---------- Under the stage ---------- */
    function seg(name,options,value,disabled){return '<div class="seg" role="group" data-seg="'+name+'">'+options.map(function(o){return '<button type="button" data-v="'+esc(o[0])+'" class="'+(o[0]===value?"on":"")+'" aria-pressed="'+(o[0]===value)+'"'+(disabled?" disabled":"")+'>'+esc(o[1])+'</button>';}).join("")+'</div>';}
    function onSeg(root,name,act){var g=root.querySelector('[data-seg="'+name+'"]');if(g)g.onclick=function(e){var b=e.target.closest("[data-v]");if(b&&!b.disabled&&!b.classList.contains("on"))act(b.dataset.v);};}
    function paintTools(){
      var box=$("psTools"),p=shown();
      if(p){
        box.innerHTML=(p.own&&p.current?'<label class="ps-zoom"><span>'+esc(T("zoom"))+'</span><input type="range" id="psZoom" min="1" max="4" step="0.01" value="'+Math.min(4,p.cropZoom||1)+'"></label>':'<span class="sub">'+esc(p.own?T("yourPicture"):p.taken||"")+'</span>');
        if($("psZoom"))$("psZoom").oninput=function(){if(st.crop){setCrop({cx:st.crop.cx,cy:st.crop.cy,zoom:Number(this.value)});saveCropSoon();}};
        return;
      }
      box.innerHTML=seg("framing",[["face",T("frFace")],["bust",T("frBust")],["body",T("frBody")],["camera",T("frCamera")]],st.s.framing)+'<span class="grow"></span>'+
        (st.s.framing==="camera"?'':seg("drag",[["turn",T("rotate")],["move",T("move")]],st.drag)+'<button type="button" class="btn btn-ghost sm" id="psReset">'+esc(T("reset"))+'</button>');
      onSeg(box,"framing",function(v){
        var f={framing:v};
        if(v==="camera"){st.tab="camera";if(!st.s.camera){var first=(st.d.cameras||[]).find(function(c){return c.id;});f.camera=first?first.id:"";}}
        // A new framing starts centred; the angle stays.
        else{f.panX=f.panY=0;f.zoom=1;}
        Object.assign(st.s,f);paintTools();paintTabs();paintPane();
        if(v!=="camera"||st.s.camera)requestShot();else showNoCamera();
      });
      onSeg(box,"drag",function(v){st.drag=v;paintTools();});
      if($("psReset"))$("psReset").onclick=resetView;
    }
    function showNoCamera(){if(st.shot){URL.revokeObjectURL(st.shot);st.shot=null;}st.error=T("noCamera");showStage();}
    function paintAlbum(){
      var box=$("psAlbum"),photos=(st.d.photos||[]).slice().reverse(),left=box.scrollLeft;
      box.innerHTML='<button type="button" role="listitem" class="ps-ph ps-tile'+(live()?" on":"")+'" data-live="1">'+icon("i-camera")+'<span>'+esc(T("camera"))+'</span></button>'+
        '<button type="button" role="listitem" class="ps-ph ps-tile" data-add="1"'+(st.busy?" disabled":"")+'>'+icon("i-plus")+'<span>'+esc(T("addPicture"))+'</span></button>'+
        photos.map(function(p){
          return '<button type="button" role="listitem" class="ps-ph'+(st.file===p.file&&!live()?" on":"")+'" data-file="'+esc(p.file)+'" aria-label="'+esc([p.own?T("yourPicture"):T("photo"),p.taken,p.current?T("inUse"):""].filter(Boolean).join(", "))+'">'+ctx.photoImg(p.file,{cx:p.cropX,cy:p.cropY,zoom:p.cropZoom})+
            (p.current?'<span class="ps-use">'+icon("i-check")+esc(T("inUse"))+'</span>':'')+'</button>';
        }).join("");
      box.scrollLeft=left;ctx.bindCrops(box);cue(box);
      box.onscroll=function(){cue(box);};
      box.onwheel=function(e){if(Math.abs(e.deltaY)>Math.abs(e.deltaX)&&box.scrollWidth>box.clientWidth){e.preventDefault();box.scrollLeft+=e.deltaY;}};
      box.onclick=function(e){
        var b=e.target.closest("button");if(!b||b.disabled)return;
        if(b.dataset.add){$("psFile").click();return;}
        if(b.dataset.live){if(!live()){st.mode="live";st.file="";paint();if(!st.shot)requestShot();}return;}
        st.mode="photo";st.file=b.dataset.file;st.crop=null;st.note="";paint();
      };
    }
    function cue(box){box.classList.toggle("more-l",box.scrollLeft>4);box.classList.toggle("more-r",box.scrollLeft+box.clientWidth<box.scrollWidth-4);}

    /* ---------- Controls ---------- */
    function tabs(){return st.s.framing==="camera"?[["camera",T("camera")]]:[["pose",T("pose")],["face",T("expression")],["light",T("light")],["bg",T("background")],["camera",T("camera")]];}
    function paintTabs(){
      var list=tabs();if(!list.some(function(t){return t[0]===st.tab;}))st.tab=list[0][0];
      $("psRight").classList.toggle("off",!live());
      $("psTabs").innerHTML=list.map(function(t){return '<button type="button" role="tab" class="tab'+(st.tab===t[0]?" on":"")+'" aria-selected="'+(st.tab===t[0])+'" data-tab="'+t[0]+'">'+esc(t[1])+'</button>';}).join("");
      $("psTabs").onclick=function(e){var b=e.target.closest("[data-tab]");if(!b||b.dataset.tab===st.tab)return;st.tab=b.dataset.tab;paintTabs();paintPane();$("psPane").scrollTop=0;};
    }
    function tile(kind,value,label,on){return '<button type="button" class="ps-opt'+(on?" on":"")+'" data-'+kind+'="'+esc(value)+'" aria-pressed="'+!!on+'"><span class="ps-pic" data-tile="'+esc(kind+":"+value)+'"></span><span class="nm" title="'+esc(label)+'">'+esc(label)+'</span></button>';}
    function slider(key,label,min,max,step,value){return '<label class="ps-sl"><span>'+esc(label)+'</span><input type="range" data-k="'+key+'" min="'+min+'" max="'+max+'" step="'+step+'" value="'+value+'"></label>';}
    function wrapYaw(v){v=((v+180)%360+360)%360-180;return v;}
    function syncSliders(){dlg.querySelectorAll("#psPane [data-k]").forEach(function(n){if(n!==document.activeElement){var v=st.s[n.dataset.k];n.value=n.dataset.k==="yaw"?wrapYaw(v):v;}});}
    function wireSliders(root){root.querySelectorAll("[data-k]").forEach(function(n){n.oninput=function(){var f={};f[n.dataset.k]=Number(n.value);change(f);};});}
    function name(prefix,id){var key=prefix+id,v=T(key);return v===key?id:v;}
    function paneCue(){var p=$("psPane");if(p)p.classList.toggle("more-b",p.scrollTop+p.clientHeight<p.scrollHeight-4);}
    function paintPane(){
      var pane=$("psPane"),s=st.s,o=st.d.studio||{},html="";
      if(st.watch)st.watch.disconnect();st.queue=[];
      if(st.tab==="pose"){
        var clip=/^clip:/.test(s.pose);
        html='<div class="ps-opts">'+[["stand",0]].concat((o.poses||[]).filter(function(p){return p!=="stand";}).map(function(p){return [p,0];}),[["scene",0]]).map(function(p){return tile("pose",p[0],name("po_",p[0]),s.pose===p[0]);}).join("")+'</div>'+
          '<div class="ps-row"><span>'+esc(T("animation"))+'</span><button type="button" class="btn sm" id="psClip">'+esc(clip?st.clipName||T("ownClip"):T("useSelectedClip"))+'</button></div>'+
          (clip?slider("poseTime",T("poseTime"),0,1,.01,s.poseTime):'')+
          '<label class="ps-row"><span>'+esc(T("hands"))+'</span><select id="psHands"><option value="">'+esc(T("ha_"))+'</option>'+(o.hands||[]).map(function(h){return '<option value="'+esc(h)+'"'+(s.hands===h?" selected":"")+'>'+esc(name("ha_",h))+'</option>';}).join("")+'</select></label>';
      }else if(st.tab==="face"){
        var faces=o.faces||[];
        html='<div class="ps-opts">'+tile("face","",T("none"),!s.face)+faces.map(function(f){return tile("face",f.id,f.name,s.face===f.id);}).join("")+'</div>'+(faces.length?'':'<p class="empty-note">'+esc(T("noFaces"))+'</p>');
      }else if(st.tab==="light"){
        html='<div class="ps-opts">'+(o.lights||[]).map(function(l){return tile("light",l,name("li_",l),s.light===l);}).join("")+'</div>'+
          (s.light==="scene"?'':slider("lightYaw",T("direction"),-180,180,1,s.lightYaw)+slider("lightPower",T("brightness"),.2,2.4,.02,s.lightPower));
      }else if(st.tab==="bg"){
        html='<div class="ps-row">'+seg("bg",[["gradient",T("gradient")],["color",T("color")],["image",T("image")]],s.bg)+'</div>'+
          (s.bg==="image"?'<div class="ps-row">'+(s.bgImage?'<span class="ps-bgimg"><img alt="" src="'+esc(photoUrl(s.bgImage))+'"></span>':'<span></span>')+'<button type="button" class="btn sm" id="psBgPick">'+esc(T("thChoose"))+'</button></div>':
           '<div class="ps-swatches">'+SWATCHES.map(function(w,i){var on=s.color.toUpperCase()===w[0]&&(s.bg==="color"||s.color2.toUpperCase()===w[1]);return '<button type="button" class="ps-sw'+(on?" on":"")+'" data-sw="'+i+'" aria-label="'+esc(w[0])+'" aria-pressed="'+on+'" style="background:'+(s.bg==="color"?w[0]:"linear-gradient("+w[0]+","+w[1]+")")+'"></button>';}).join("")+'</div>'+
           '<label class="ps-row"><span>'+esc(s.bg==="color"?T("color"):T("topColor"))+'</span><input type="color" data-c="color" value="'+esc(s.color)+'"></label>'+(s.bg==="gradient"?'<label class="ps-row"><span>'+esc(T("bottomColor"))+'</span><input type="color" data-c="color2" value="'+esc(s.color2)+'"></label>':''));
      }else if(s.framing==="camera"){
        var cams=st.d.cameras||[];
        html='<label class="ps-row"><span>'+esc(T("frCamera"))+'</span><select id="psCam">'+(s.camera?'':'<option value="">'+esc(T("none"))+'</option>')+cams.map(function(c){return '<option value="'+esc(c.id||c.reference)+'"'+(c.id&&c.id===s.camera?" selected":"")+'>'+esc(c.path)+'</option>';}).join("")+'</select></label>'+
          '<div class="ps-row ps-btns"><button type="button" class="btn sm" id="psCamNew">'+esc(T("thNewCamera"))+'</button><button type="button" class="btn sm" id="psCamView">'+esc(T("thFromView"))+'</button><button type="button" class="btn sm" id="psCamShot"'+(s.camera?"":" disabled")+'>'+esc(T("refresh"))+'</button></div>';
      }else html=slider("yaw",T("angle"),-180,180,1,wrapYaw(s.yaw))+slider("pitch",T("height"),-60,60,1,s.pitch)+slider("zoom",T("zoom"),.3,4,.01,s.zoom)+slider("roll",T("tilt"),-45,45,1,s.roll)+slider("fov",T("fov"),8,80,1,s.fov);
      pane.innerHTML=html;wireSliders(pane);paneCue();pane.onscroll=paneCue;
      pane.onclick=function(e){
        var b=e.target.closest("[data-pose],[data-face],[data-light],[data-sw]");if(!b)return;
        if(b.dataset.sw!=null){var w=SWATCHES[+b.dataset.sw];change({color:w[0],color2:w[1]});paintPane();return;}
        var kind=b.dataset.pose!=null?"pose":b.dataset.face!=null?"face":"light",f={};f[kind]=b.dataset[kind];if(kind==="pose")f.poseTime=0;
        var again=kind==="light"&&(st.s.light==="scene")!==(f.light==="scene")||kind==="pose"&&/^clip:/.test(st.s.pose);
        change(f);
        if(again){paintPane();return;}
        pane.querySelectorAll("[data-"+kind+"]").forEach(function(n){var on=n===b;n.classList.toggle("on",on);n.setAttribute("aria-pressed",String(on));});
      };
      onSeg(pane,"bg",function(v){change({bg:v});paintPane();if(v==="image"&&!st.s.bgImage)$("psBgFile").click();});
      pane.querySelectorAll("[data-c]").forEach(function(n){n.oninput=function(){var f={};f[n.dataset.c]=n.value;change(f);};n.onchange=paintPane;});
      if($("psHands"))$("psHands").onchange=function(){change({hands:this.value});};
      if($("psBgPick"))$("psBgPick").onclick=function(){$("psBgFile").click();};
      if($("psClip"))$("psClip").onclick=function(){
        ctx.api("/api/look_studio_clip",{method:"GET"}).then(function(c){if(!st)return;if(!c||!c.id){ctx.toast(T("selectClip"));return;}st.clipName=c.name;change({pose:c.id,poseTime:0});paintPane();}).catch(function(e){ctx.toast(e.message,"err");});
      };
      if($("psCam"))$("psCam").onchange=function(){pickCamera(this.value);};
      if($("psCamNew"))$("psCamNew").onclick=function(){addCamera("auto");};
      if($("psCamView"))$("psCamView").onclick=function(){addCamera("view");};
      if($("psCamShot"))$("psCamShot").onclick=function(){st.error="";requestShot();};
      if(pane.querySelector("[data-tile]"))watchTiles(pane);
    }
    function pickCamera(ref){if(!ref)return;if(!/^iid:/.test(ref)){change({camera:ref});paintPane();return;}addCamera(ref);}
    function addCamera(from){
      var mine=st;
      ctx.api("/api/look_thumb_camera?from="+encodeURIComponent(from)).then(function(r){
        if(!r||!r.ok)throw new Error(r&&r.message||T("failed"));if(st!==mine)return;
        st.s.camera=r.message;st.error="";
        return load(mine).then(function(){if(st===mine){paintPane();requestShot();}});
      }).catch(function(e){ctx.toast(e.message,"err");});
    }
    // What the next upload does with the picture on VRChat.
    function paintUpload(){
      var d=st.d,every=d.source!=="image"&&d.update==="always",sends=d.update==="always";
      $("psUpload").innerHTML='<label class="ps-row"><span>'+esc(T("sendPicture"))+'</span><input type="checkbox" class="sw" id="psSend"'+(sends?" checked":"")+'></label>'+
        '<label class="ps-row"><span>'+esc(T("everyUpload"))+'</span><input type="checkbox" class="sw" id="psEvery"'+(every?" checked":"")+'></label>';
      $("psSend").onchange=function(){var on=this.checked;act("set",function(){return post("/api/look_thumb_set?id="+encodeURIComponent(st.id)+"&update="+(on?"always":"keep"));});};
      $("psEvery").onchange=function(){var on=this.checked;act("set",function(){return post("/api/look_studio_save?id="+encodeURIComponent(st.id)+"&auto="+(on?1:0)+(on?"&s="+wire(st.s):""));});};
    }

    /* ---------- Actions ---------- */
    function post(url,options){return ctx.api(url,options).then(function(r){if(!r||!r.ok)throw new Error(r&&r.message||T("failed"));return r;});}
    function act(kind,work){
      var mine=st;if(!mine||mine.busy)return Promise.resolve();
      mine.busy=kind;mine.note="";paintFoot();
      return Promise.resolve().then(work).then(function(r){mine.busy="";if(st===mine)return reload().then(function(){return r;});ctx.changed(mine.id);return r;})
        .catch(function(e){mine.busy="";if(st===mine){mine.note=e.message;paint();}else ctx.toast(e.message,"err");});
    }
    function take(retake,settings){
      var mine=st;
      act(retake?"retake":"take",function(){
        return ctx.settled().then(function(){return post("/api/look_photo_take?id="+encodeURIComponent(mine.id)+(settings?"&s="+wire(settings):"")+(retake?"&retake="+encodeURIComponent(retake):""),{timeout:180000});}).then(function(r){
          if(st===mine){
            flash();
            if(retake){mine.replacing="";mine.mode="photo";mine.file=r.file;}
          }
          if(!r.used&&!retake)ctx.toast(T("ownKept"),"",{label:T("useNewPhoto"),act:function(){use(mine.id,r.file);}});
          return r;
        });
      }).then(function(r){if(r&&st===mine&&!retake){var b=$("psAlbum").querySelector('[data-file="'+CSS.escape(r.file)+'"]');if(b){b.classList.add("new");b.scrollIntoView({inline:"nearest",block:"nearest"});}}});
    }
    function flash(){var f=$("psFlash");if(!f)return;f.classList.remove("go");void f.offsetWidth;f.classList.add("go");}
    function use(id,file){
      return post("/api/look_photo_use?id="+encodeURIComponent(id)+"&file="+encodeURIComponent(file)).then(function(){if(st&&st.id===id)return reload();return ctx.changed(id);}).catch(function(e){ctx.toast(e.message,"err");});
    }
    function removePhoto(p){
      if(!confirm(T(p.own?"removePictureQ":"removePhotoQ")))return;
      act("remove",function(){return post("/api/look_photo_remove?id="+encodeURIComponent(st.id)+"&file="+encodeURIComponent(p.file));});
    }
    function addPicture(file){
      act("add",function(){
        return ctx.prepareImage(file).then(function(blob){return post("/api/look_photo_add?id="+encodeURIComponent(st.id),{method:"POST",body:blob,headers:{"Content-Type":"application/octet-stream"},timeout:60000});})
          .then(function(r){if(st){st.mode="photo";st.file=r.file;st.crop=null;}return r;});
      });
    }
    function addBackground(file){
      var mine=st;
      ctx.prepareImage(file).then(function(blob){return post("/api/look_photo_add?id="+encodeURIComponent(mine.id)+"&as=background",{method:"POST",body:blob,headers:{"Content-Type":"application/octet-stream"},timeout:60000});})
        .then(function(r){if(st===mine){change({bg:"image",bgImage:r.file});paintPane();}}).catch(function(e){ctx.toast(e.message,"err");});
    }
    function adjust(p){
      st.s=parse(p.studio);st.replacing=p.file;st.mode="live";st.file="";
      if(st.shot){URL.revokeObjectURL(st.shot);st.shot=null;}
      paint();requestShot();
    }
    function forEveryLook(){
      var mine=st;
      post("/api/look_studio_save?id=default&s="+wire(Object.assign({},mine.s,{saved:true}))).then(function(){ctx.toast(T("allLooksSaved"),"ok");}).catch(function(e){ctx.toast(e.message,"err");});
    }
    function paintFoot(){
      var foot=$("psFoot");if(!foot)return;
      var p=shown(),busy=!!st.busy,off=busy?" disabled":"",html="";
      function primary(id,label,kind){return '<button type="button" class="btn btn-primary ps-go" id="'+id+'"'+off+'>'+(st.busy===kind?ctx.spinner():kind==="take"||kind==="retake"?icon("i-camera"):"")+'<span>'+esc(st.busy===kind?T("taking"):label)+'</span></button>';}
      if(p)html=(p.own?'':'<button type="button" class="btn" id="psAdjust"'+off+'>'+esc(T("adjust"))+'</button><button type="button" class="btn" id="psRetake"'+off+'>'+(st.busy==="retake"?ctx.spinner():'')+esc(T("retake"))+'</button>')+
        (p.current?'':'<button type="button" class="btn btn-primary" id="psUse"'+off+'>'+esc(T("usePhoto"))+'</button>');
      else if(st.replacing)html='<button type="button" class="btn" id="psTake"'+off+'>'+esc(T("takeNew"))+'</button>'+primary("psReplace",T("retake"),"retake");
      else html=primary("psTake",T("takePhoto"),"take");
      foot.innerHTML=(p?'<a class="btn btn-ghost" href="'+esc(photoUrl(p.file))+'" download="'+esc(ctx.lookName(st.id).replace(/[\\/:*?"<>|]/g,"_"))+(/\.png$/.test(p.file)?".png":".jpg")+'">'+esc(T("download"))+'</a><button type="button" class="btn btn-ghost btn-danger" id="psRemove"'+(st.busy?" disabled":"")+'>'+esc(T("remove"))+'</button>':'<button type="button" class="btn" id="psAll"'+off+'>'+esc(T("useForAll"))+'</button>')+'<span class="grow ps-note warn-t" role="status">'+esc(st.note||"")+'</span>'+html;
      if($("psRemove"))$("psRemove").onclick=function(){removePhoto(p);};
      if($("psAll"))$("psAll").onclick=forEveryLook;
      if($("psTake"))$("psTake").onclick=function(){st.replacing="";take("",st.s);};
      if($("psReplace"))$("psReplace").onclick=function(){take(st.replacing,st.s);};
      if($("psRetake"))$("psRetake").onclick=function(){take(p.file,null);};
      if($("psAdjust"))$("psAdjust").onclick=function(){adjust(p);};
      if($("psUse"))$("psUse").onclick=function(){act("use",function(){return post("/api/look_photo_use?id="+encodeURIComponent(st.id)+"&file="+encodeURIComponent(p.file));});};
    }
    document.addEventListener("paste",function(e){
      if(!st||!$("psStage")||st.busy)return;
      var items=(e.clipboardData&&e.clipboardData.items)||[];
      for(var i=0;i<items.length;i++)if(items[i].kind==="file"&&/^image\//.test(items[i].type)){e.preventDefault();addPicture(items[i].getAsFile());return;}
    });
    return {open:open,use:use};
  }
  global.WardrobePhotoStudio={create:create};
})(window);
