/* Avatar Wardrobe V2. Same Unity API as the classic page; a new shell built around Looks:
   top bar (avatar, Library · Looks · Tools, status) · catalog · Wearing panel with the look picker.
   The Looks page manages looks and uploads several at once. Item details open in a dialog,
   Fit is a focused full-screen view, upload is one list dialog for 1..n Looks. */
(function(){
  "use strict";
  var R=window.WardrobeRuntime,esc=R.escape,$=function(id){return document.getElementById(id);};
  var TAPES=["pink","yellow","green","blue","orange","violet"];

  /* ---------- Copy ---------- */
  var STR={
    en:{thumbnail:"Thumbnail",thDefault:"Default",thDefaultTitle:"Default thumbnail",thCamera:"Camera",thImage:"Image",thOnUpload:"On upload",thReplace:"Replace",thKeep:"Keep",
      thNewCamera:"New camera",thFromView:"From view",thChoose:"Choose image",thRender:"Render",thFreeze:"Use as image",thZoom:"Zoom",thEditDefault:"Edit default",
      thFollows:"{0} · {1}",thImageType:"Use an image file",library:"Library",current:"Current",looks:"Looks",newLook:"New look",allLooks:"All looks",wardrobe:"Wardrobe",tools:"Tools",menuLayout:"Menu layout",avatarEditor:"Avatar editor",
      connecting:"Connecting…",settings:"Settings",search:"Search",compatible:"Compatible",all:"All",filter:"Filter",show:"Show",showDefault:"Catalog",
      showWorn:"Worn",showReview:"Review",showHidden:"Hidden",creator:"Creator",tag:"Tag",sort:"Sort",sortNewest:"Newest",sortUsed:"Recently used",
      sortName:"Name",hideNoPreview:"Hide no-preview",editTags:"Edit tags",reset:"Reset",typeAll:"All",typeOutfits:"Outfits",typeHair:"Hair",
      typeGimmicks:"Gimmicks",selectAll:"Select all",clear:"Clear",objects:"Objects",materials:"Materials",sharedItems:"Shared items",allItems:"All items",upload:"Upload",
      synced:"Synced",offline:"Unity offline",unityBusy:"Unity busy",indexing:"Indexing {0} / {1}",pending:"{0} pending",failedN:"{0} failed",
      wearing:"Wearing",nothingWorn:"Nothing worn",allCreators:"All creators",loading:"Loading…",noMatch:"No matches",clearFilters:"Clear filters",
      chooseAvatar:"Choose an avatar",noItems:"No items yet. Import outfits in Unity.",retry:"Retry",loadError:"Couldn't load items",
      wear:"Wear",wearOptions:"More wear options",replaceV:"Replace {0}",replace:"Replace",addCopy:"Add copy",fit:"Fit",remove:"Remove",removeConfirm:"Remove {0} from {1}?",
      menuGroup:"Menu group",none:"None",newGroup:"New group",groupName:"Group name",partToggles:"Part toggles",blendshapeSync:"Blendshape sync",
      more:"More",markCompatible:"Mark compatible",aiName:"Clean up name",report:"Report misclassification",look:"Look",apply:"Apply",cancel:"Cancel",
      discard:"Discard",unsaved:"Unsaved",applying:"Applying…",saved:"Saved",source:"Source",setup:"Setup",confidence:"Confidence",mats:"Materials",
      parts:"Parts",yes:"Yes",no:"No",shapeChanges:"Shape changes",blendshape:"Blendshape",mode:"Mode",value:"Value",whileW:"While",modeSet:"Set",
      modeDelete:"Delete",modeRadial:"Radial",whileWorn:"Worn",radialName:"Menu name",mesh:"Mesh",add:"Add",radials:"{0} radials · {1} bits",radial1:"1 radial · {1} bits",
      noMesh:"No blendshape meshes",copies:"Applies to {0} copies",discardChanges:"Discard unsaved changes?",lookName:"Look name",rename:"Rename",
      del:"Delete",deleteLook:"Delete {0}? Items stay in the project.",notUploaded:"Not uploaded",selectedN:"{0} selected",uploadN:"Upload {0}",
      uploadLook:"Upload look",uploadLooks:"Upload {0} looks",newU:"New",updateU:"Update",noPlatform:"No platform",invalidId:"Invalid avatar ID",
      missing:"Missing",rights:"I own the rights to this content",rightsSub:"AW confirms VRChat's ownership prompt",private:"Private",public:"Public",
      uploadingN:"Uploading {0} / {1}",done:"Done",queued:"Queued",cancelAll:"Cancel all",resultN:"{0} of {1} uploaded",failed:"Failed",log:"Log",
      close:"Close",blockPending:"Wait for changes to finish",blockSdk:"Sign in to the VRChat SDK in Unity",blockBusy:"An upload is running",restartHigh:"Restart Unity when memory runs high",restartSub:"Between looks, above {0} GB, Unity restarts and the upload carries on. Using {1} GB now.",restartGb:"GB limit",restartN:"Unity restarted {0}× to free memory",
      changedReview:"Looks changed. Check again.",uploadAvatar:"Upload avatar",avatarName:"Name",buildCheck:"Build check",checking:"Checking…",
      working:"Working…",activity:"Activity",changes:"Changes",noChanges:"No changes",index:"Index",indexChanges:"Index changes",itemsN:"{0} items",itemN:"1 item",exists:"Exists",
      previews:"Previews",connected:"Unity connected",dismiss:"Dismiss",notConfirmed:"Not confirmed by Unity",stApplying:"Applying",stQueued:"Queued",
      general:"General",language:"Language",auto:"Auto",itemSize:"Item size",lookSize:"Look size",updateAvail:"{0} available",whatsNew:"What's new",
      multipleLooks:"Multiple looks",baseAvatar:"Base avatar",automatic:"Automatic",maintenance:"Maintenance",reindex:"Reindex",clearCache:"Clear cache",
      regenToggles:"Regenerate toggles",migrate:"Migrate legacy presets",checkPreviews:"Check previews",help:"Help",reportProblem:"Report a problem",
      classic:"Classic UI",unsavedScene:"Unsaved scene",version:"Version",newVersion:"Version {0}",wornIn:"Worn in {0}",copyN:"Copy {0}",
      chooseCopy:"Choose a copy",uploadsBlocked:"Upload unavailable",noLooks:"No looks yet",undo:"Undo",copyLabel:"{0} · {1}",qWear:"Wearing…",qRemove:"Removing…",qSaving:"Saving…",lookNotCreated:"Look not created",qWaiting:"Waiting for Unity",savingN:"Saving {0}…",actWear:"Wear {0}",actRemove:"Remove {0}",switchLook:"Switch to {0}",renameQ:"Rename {0}",deleteQ:"Delete {0}",createQ:"New look {0}",settingsQ:"Settings · {0}",fitQ:"Fit · {0}",compatQ:"Mark compatible · {0}",groupQ:"New group {0}",waitChanges:"Waiting for {0} changes…",avatarChanged:"The avatar changed before this was applied",layout:"Layout",listView:"List",gridView:"Grid",colItems:"Items",colPlatforms:"Platforms",colStatus:"Status",colLast:"Last upload",uploaded:"Uploaded",itemsN:"{0} items",openLibrary:"Open in Library",avatarId:"Avatar ID",idPlaceholder:"Set on first upload",save:"Save",platformsQ:"Platforms · {0}",idQ:"Avatar ID · {0}",includeQ:"Selection · {0}",menuGroups:"Menu groups",noGroup:"No group",groupAssignQ:"Menu group · {0}",renameGroupQ:"Rename {0}",deleteGroupQ:"Delete {0}",deleteGroup:"Delete {0}? Its items stay worn.",noLookMatch:"No matching looks",lookDetails:"Look details",locate:"Show in Unity",noItemsLook:"Nothing in this look",groupItemsN:"{0} items",tabItems:"Items",newGroup:"New group",copyTo:"Copy to…",copyLook:"Copy {0}",copyLooks:"Copy {0} looks",toAvatar:"To",sameName:"Same name",addNew:"Add as new",addTo:"Add to it",copyBtn:"Copy",copyQ:"Copy to {0}",copied:"Copied to {1}",notCopiedN:"Not copied: {0}",otherVariantN:"Other variants: {0}",alreadyN:"Already there: {0}",cantCopyN:"Can't copy: {0}",noOtherAvatar:"No other avatar in the open scenes",details:"Details",useVariant:"Uses {0}",alreadyThere:"Already there",noVariant:"No variant for this avatar"},
    ja:{thumbnail:"サムネイル",thDefault:"デフォルト",thDefaultTitle:"デフォルトのサムネイル",thCamera:"カメラ",thImage:"画像",thOnUpload:"アップロード時",thReplace:"更新",thKeep:"維持",
      thNewCamera:"新しいカメラ",thFromView:"シーンビューから",thChoose:"画像を選択",thRender:"レンダリング",thFreeze:"画像として使う",thZoom:"ズーム",thEditDefault:"デフォルトを編集",
      thFollows:"{0} · {1}",thImageType:"画像ファイルを使ってください",library:"ライブラリ",current:"現在",looks:"ルック",newLook:"新しいルック",allLooks:"すべてのルック",wardrobe:"ワードローブ",tools:"ツール",menuLayout:"メニュー配置",avatarEditor:"アバターエディター",
      connecting:"接続中…",settings:"設定",search:"検索",compatible:"対応",all:"すべて",filter:"フィルター",show:"表示",showDefault:"カタログ",
      showWorn:"着用中",showReview:"要確認",showHidden:"非表示",creator:"ショップ",tag:"タグ",sort:"並び順",sortNewest:"新しい順",sortUsed:"最近使った順",
      sortName:"名前",hideNoPreview:"プレビューなしを隠す",editTags:"タグを編集",reset:"リセット",typeAll:"すべて",typeOutfits:"衣装",typeHair:"髪",
      typeGimmicks:"ギミック",selectAll:"すべて選択",clear:"クリア",objects:"オブジェクト",materials:"マテリアル",sharedItems:"共通アイテム",allItems:"すべてのアイテム",upload:"アップロード",
      synced:"同期済み",offline:"Unity オフライン",unityBusy:"Unity 処理中",indexing:"インデックス中 {0} / {1}",pending:"{0} 件処理中",failedN:"{0} 件失敗",
      wearing:"着用中",nothingWorn:"何も着ていません",allCreators:"すべてのショップ",loading:"読み込み中…",noMatch:"一致なし",clearFilters:"フィルターを解除",
      chooseAvatar:"アバターを選択",noItems:"アイテムがありません。Unity で衣装をインポートしてください。",retry:"再試行",loadError:"読み込めませんでした",
      wear:"着る",wearOptions:"その他の着用方法",replaceV:"{0} と入れ替え",replace:"入れ替え",addCopy:"コピーを追加",fit:"フィット",remove:"外す",removeConfirm:"{1} から {0} を外しますか？",
      menuGroup:"メニューグループ",none:"なし",newGroup:"新しいグループ",groupName:"グループ名",partToggles:"パーツトグル",blendshapeSync:"Blendshape Sync",
      more:"その他",markCompatible:"対応としてマーク",aiName:"名前を整理",report:"分類の誤りを報告",look:"ルック",apply:"適用",cancel:"キャンセル",
      discard:"破棄",unsaved:"未適用",applying:"適用中…",saved:"保存しました",source:"ソース",setup:"セットアップ",confidence:"信頼度",mats:"マテリアル",
      parts:"パーツ",yes:"はい",no:"いいえ",shapeChanges:"シェイプ変更",blendshape:"ブレンドシェイプ",mode:"モード",value:"値",whileW:"条件",modeSet:"Set",
      modeDelete:"Delete",modeRadial:"Radial",whileWorn:"着用時",radialName:"メニュー名",mesh:"メッシュ",add:"追加",radials:"Radial {0} 個 · {1} bit",radial1:"Radial 1 個 · {1} bit",
      noMesh:"ブレンドシェイプのあるメッシュがありません",copies:"{0} 個のコピーに適用",discardChanges:"未適用の変更を破棄しますか？",lookName:"ルック名",rename:"名前を変更",
      del:"削除",deleteLook:"{0} を削除しますか？アイテムはプロジェクトに残ります。",notUploaded:"未アップロード",selectedN:"{0} 件選択",uploadN:"{0} 件をアップロード",
      uploadLook:"ルックをアップロード",uploadLooks:"{0} 件のルックをアップロード",newU:"新規",updateU:"更新",noPlatform:"プラットフォームなし",invalidId:"アバター ID が無効",
      missing:"見つかりません",rights:"このコンテンツの権利を所有しています",rightsSub:"VRChat の所有権確認は AW が承認します",private:"Private",public:"Public",
      uploadingN:"アップロード中 {0} / {1}",done:"完了",queued:"待機中",cancelAll:"すべてキャンセル",resultN:"{1} 件中 {0} 件アップロード",failed:"失敗",log:"ログ",
      close:"閉じる",blockPending:"変更の適用が終わるまでお待ちください",blockSdk:"Unity で VRChat SDK にログインしてください",blockBusy:"アップロード実行中",restartHigh:"メモリ使用量が高いとき Unity を再起動",restartSub:"ルックの合間に {0} GB を超えると Unity を再起動し、アップロードを続けます。現在 {1} GB。",restartGb:"GB 上限",restartN:"メモリ解放のため Unity を {0} 回再起動",
      changedReview:"ルックが変更されました。もう一度確認してください。",uploadAvatar:"アバターをアップロード",avatarName:"名前",buildCheck:"ビルドチェック",checking:"確認中…",
      working:"処理中…",activity:"アクティビティ",changes:"変更",noChanges:"変更なし",index:"インデックス",indexChanges:"変更をインデックス",itemsN:"{0} 件",itemN:"1 件",exists:"あり",
      previews:"プレビュー",connected:"Unity 接続中",dismiss:"閉じる",notConfirmed:"Unity で確認できません",stApplying:"適用中",stQueued:"待機中",
      general:"一般",language:"言語",auto:"自動",itemSize:"アイテムサイズ",lookSize:"ルックのサイズ",updateAvail:"{0} が利用可能",whatsNew:"更新内容",
      multipleLooks:"複数のルック",baseAvatar:"素体",automatic:"自動",maintenance:"メンテナンス",reindex:"再インデックス",clearCache:"キャッシュを削除",
      regenToggles:"トグルを再生成",migrate:"旧プリセットを移行",checkPreviews:"プレビューを確認",help:"ヘルプ",reportProblem:"問題を報告",
      classic:"従来の UI",unsavedScene:"未保存のシーン",version:"バージョン",newVersion:"バージョン {0}",wornIn:"{0} で着用中",copyN:"コピー {0}",
      chooseCopy:"コピーを選択",uploadsBlocked:"アップロードできません",noLooks:"ルックがありません",undo:"元に戻す",copyLabel:"{0} · {1}",qWear:"着用中…",qRemove:"外しています…",qSaving:"保存中…",lookNotCreated:"ルックを作成できませんでした",qWaiting:"Unity を待っています",savingN:"{0} 件を保存中…",actWear:"{0} を着る",actRemove:"{0} を外す",switchLook:"{0} に切り替え",renameQ:"{0} の名前を変更",deleteQ:"{0} を削除",createQ:"ルックを作成: {0}",settingsQ:"設定 · {0}",fitQ:"フィット · {0}",compatQ:"対応にする · {0}",groupQ:"グループを作成: {0}",waitChanges:"{0} 件の変更を待っています…",avatarChanged:"適用前にアバターが変わりました",layout:"表示",listView:"リスト",gridView:"グリッド",colItems:"アイテム",colPlatforms:"プラットフォーム",colStatus:"状態",colLast:"最終アップロード",uploaded:"アップロード済み",itemsN:"{0} 件",openLibrary:"ライブラリで開く",avatarId:"アバター ID",idPlaceholder:"初回アップロード時に設定",save:"保存",platformsQ:"プラットフォーム · {0}",idQ:"アバター ID · {0}",includeQ:"選択 · {0}",menuGroups:"メニューグループ",noGroup:"グループなし",groupAssignQ:"メニューグループ · {0}",renameGroupQ:"{0} の名前を変更",deleteGroupQ:"{0} を削除",deleteGroup:"{0} を削除しますか？アイテムは着たままです。",noLookMatch:"一致するルックがありません",lookDetails:"ルックの詳細",locate:"Unity で表示",noItemsLook:"このルックには何もありません",groupItemsN:"{0} 件",tabItems:"アイテム",newGroup:"新しいグループ",copyTo:"コピー先…",copyLook:"{0} をコピー",copyLooks:"{0} 件のルックをコピー",toAvatar:"コピー先",sameName:"同じ名前",addNew:"新規に追加",addTo:"そこに追加",copyBtn:"コピー",copyQ:"{0} にコピー",copied:"{1} にコピーしました",notCopiedN:"{0} 件はコピーできませんでした",otherVariantN:"別バリエーション {0} 件",alreadyN:"{0} 件は追加済み",cantCopyN:"{0} 件はコピー不可",noOtherAvatar:"開いているシーンに他のアバターがありません",details:"詳細",useVariant:"{0} を使用",alreadyThere:"追加済み",noVariant:"このアバター用のバリエーションがありません"}
  };
  Object.assign(STR.en,{photo:"Photo",photos:"Photos",takePhoto:"Take photo",takePhotos:"Take photos",takeNew:"Take new photo",retake:"Retake",taking:"Taking photo…",photoStudio:"Photo studio",
    livePreview:"Live preview",yourPicture:"Your picture",addPicture:"Add picture",usePhoto:"Use photo",useNewPhoto:"Use new photo",inUse:"In use",adjust:"Adjust",download:"Download",camera:"Camera",zoom:"Zoom",
    ownKept:"The new photo is in the album. Your own picture is still in use.",removePhotoQ:"Remove this photo?",removePictureQ:"Remove your picture from this look?",shotFailed:"Unity couldn't take the photo.",
    frFace:"Face",frBust:"Upper body",frBody:"Full body",frCamera:"Scene camera",noCamera:"Choose a camera from the scene, or add one.",refresh:"Refresh",rotate:"Rotate",move:"Move",
    pose:"Pose",expression:"Expression",light:"Light",background:"Background",animation:"Animation",useSelectedClip:"Use selected clip",ownClip:"Your animation",selectClip:"Select an animation clip in Unity's Project window first.",poseTime:"Time",
    hands:"Hands",noFaces:"This avatar has no expression animations.",direction:"Direction",brightness:"Brightness",gradient:"Gradient",color:"Color",image:"Image",topColor:"Top color",bottomColor:"Bottom color",
    angle:"Angle",height:"Height",tilt:"Tilt",fov:"Field of view",sendPicture:"Update picture on VRChat",everyUpload:"Take a new photo on every upload",useForAll:"Use for all looks",allLooksSaved:"Looks without settings of their own now use this setup.",
    po_stand:"Standing",po_hips:"Hands on hips",po_wave:"Wave",po_peace:"Peace",po_cheer:"Cheer",po_paws:"Cat paws",po_shy:"Shy",po_think:"Thinking",po_salute:"Salute",po_reach:"Reach out",po_scene:"As in scene",
    ha_:"From pose",ha_relaxed:"Relaxed",ha_open:"Open",ha_fist:"Fist",ha_peace:"Peace",ha_point:"Point",ha_thumbsup:"Thumbs up",ha_rock:"Rock",ha_gun:"Finger gun",
    li_soft:"Soft",li_studio:"Studio",li_dramatic:"Dramatic",li_warm:"Warm",li_neon:"Neon",li_scene:"As in scene",
    prevLook:"Previous look ([)",nextLook:"Next look (])",wearNew:"Wear in new look",wearIn:"Wear in {0}",addedTo:"{0} added to {1}.",addItems:"Add items",nameLook:"Look name",
    photosN:"Taking photo {0} of {1}",photosDone:"Photos taken: {0}.",photosKept:"Your own pictures were kept: {0}.",photosFailed:"Photos not taken: {0}.",noPhotoOne:"1 look has no photo.",noPhotoN:"{0} looks have no photo.",
    sharedWith:"Shared with",sharedScenes:"Same VRChat avatar in {0}",separate:"Use separate avatar",separateQ:"Give {0} its own VRChat avatar? The next upload creates a new one, and the other scenes keep the current one.",
    linkFound:"This look is already on VRChat from the scene {0}.",linkFoundOne:"1 look is already on VRChat from another scene.",linkFoundN:"{0} looks are already on VRChat from another scene.",useThatAvatar:"Update that avatar",keepSeparate:"Create a new one",
    useOther:"Use another look's avatar…",useOtherTitle:"Use another look's avatar",noLinks:"No other uploaded looks in this project.",linkQ:"VRChat avatar · {0}",vrcAvatar:"VRChat avatar"});
  Object.assign(STR.ja,{photo:"写真",photos:"写真",takePhoto:"写真を撮る",takePhotos:"写真を撮る",takeNew:"新しく撮る",retake:"撮り直す",taking:"撮影中…",photoStudio:"フォトスタジオ",
    livePreview:"ライブプレビュー",yourPicture:"自分の画像",addPicture:"画像を追加",usePhoto:"この写真を使う",useNewPhoto:"新しい写真を使う",inUse:"使用中",adjust:"調整",download:"ダウンロード",camera:"カメラ",zoom:"ズーム",
    ownKept:"新しい写真をアルバムに追加しました。自分の画像はそのまま使われます。",removePhotoQ:"この写真を削除しますか？",removePictureQ:"このルックから自分の画像を削除しますか？",shotFailed:"Unity で撮影できませんでした。",
    frFace:"顔",frBust:"上半身",frBody:"全身",frCamera:"シーンカメラ",noCamera:"シーンのカメラを選ぶか、新しく追加してください。",refresh:"更新",rotate:"回転",move:"移動",
    pose:"ポーズ",expression:"表情",light:"ライト",background:"背景",animation:"アニメーション",useSelectedClip:"選択中のクリップを使う",ownClip:"自分のアニメーション",selectClip:"先に Unity の Project ウィンドウでアニメーションクリップを選択してください。",poseTime:"時間",
    hands:"手",noFaces:"このアバターには表情アニメーションがありません。",direction:"向き",brightness:"明るさ",gradient:"グラデーション",color:"単色",image:"画像",topColor:"上の色",bottomColor:"下の色",
    angle:"角度",height:"高さ",tilt:"傾き",fov:"視野角",sendPicture:"VRChat の画像を更新",everyUpload:"アップロードごとに撮影",useForAll:"すべてのルックに使う",allLooksSaved:"個別の設定がないルックは、この設定を使います。",
    po_stand:"立ち",po_hips:"腰に手",po_wave:"手を振る",po_peace:"ピース",po_cheer:"バンザイ",po_paws:"猫の手",po_shy:"照れ",po_think:"考える",po_salute:"敬礼",po_reach:"手を伸ばす",po_scene:"シーンのまま",
    ha_:"ポーズに合わせる",ha_relaxed:"自然",ha_open:"開く",ha_fist:"グー",ha_peace:"ピース",ha_point:"指さし",ha_thumbsup:"サムズアップ",ha_rock:"ロック",ha_gun:"指鉄砲",
    li_soft:"ソフト",li_studio:"スタジオ",li_dramatic:"ドラマチック",li_warm:"暖色",li_neon:"ネオン",li_scene:"シーンのまま",
    prevLook:"前のルック ([)",nextLook:"次のルック (])",wearNew:"新しいルックで着る",wearIn:"{0} で着る",addedTo:"{0} を {1} に追加しました。",addItems:"アイテムを追加",nameLook:"ルック名",
    photosN:"撮影中 {0} / {1}",photosDone:"{0} 件撮影しました。",photosKept:"自分の画像 {0} 件はそのままです。",photosFailed:"{0} 件は撮影できませんでした。",noPhotoOne:"1 件のルックに写真がありません。",noPhotoN:"{0} 件のルックに写真がありません。",
    sharedWith:"共有中",sharedScenes:"{0} と同じ VRChat アバター",separate:"別のアバターにする",separateQ:"{0} を別の VRChat アバターにしますか？次のアップロードで新しく作成されます。他のシーンは今のアバターのままです。",
    linkFound:"このルックはシーン {0} から VRChat にアップロード済みです。",linkFoundOne:"1 件のルックは別のシーンからアップロード済みです。",linkFoundN:"{0} 件のルックは別のシーンからアップロード済みです。",useThatAvatar:"そのアバターを更新",keepSeparate:"新しく作成",
    useOther:"別のルックのアバターを使う…",useOtherTitle:"別のルックのアバターを使う",noLinks:"このプロジェクトに他のアップロード済みルックはありません。",linkQ:"VRChat アバター · {0}",vrcAvatar:"VRChat アバター"});
  var langCode="en",langTable={},langList=[];
  function fmt(v,args){for(var a=0;a<args.length;a++)v=v.split("{"+a+"}").join(args[a]==null?"":args[a]);return v;}
  function T(key){var v=(STR[langCode]&&STR[langCode][key])||STR.en[key]||langTable[key]||key;return fmt(v,Array.prototype.slice.call(arguments,1));}
  // lang.json lookups for shared modules: return the key itself when missing so their fallbacks apply.
  function LT(key){var v=langTable[key]!=null?langTable[key]:key;return fmt(v,Array.prototype.slice.call(arguments,1));}
  function loadLangs(){
    return R.request("/lang.json",{method:"GET"}).then(function(d){
      langList=(d&&d.langs)||[];
      var codes=langList.map(function(l){return l.code;}),pick=R.stored("wardrobeLang","");
      if(!pick||codes.indexOf(pick)<0){
        pick="en";var navs=[];try{navs=navigator.languages||[navigator.language];}catch(_){}
        outer:for(var i=0;i<navs.length;i++){var n=String(navs[i]||"").toLowerCase();for(var c=0;c<codes.length;c++)if(n===codes[c]||n.indexOf(codes[c]+"-")===0){pick=codes[c];break outer;}}
      }
      langCode=pick;var table={};
      langList.forEach(function(l){if(l.code===langCode)(l.strings||[]).forEach(function(e){table[e.k]=e.v;});});
      langList.forEach(function(l){if(l.code==="en")(l.strings||[]).forEach(function(e){if(table[e.k]==null)table[e.k]=e.v;});});
      langTable=table;R.setLanguage(langCode,LT);document.documentElement.lang=langCode;
    }).catch(function(){});
  }
  function applyStrings(root){
    (root||document).querySelectorAll("[data-t]").forEach(function(n){n.textContent=T(n.dataset.t);});
    (root||document).querySelectorAll("[data-t-ph]").forEach(function(n){n.placeholder=T(n.dataset.tPh);});
    (root||document).querySelectorAll("[data-t-title]").forEach(function(n){n.title=T(n.dataset.tTitle);});
    (root||document).querySelectorAll("[data-t-aria]").forEach(function(n){n.setAttribute("aria-label",T(n.dataset.tAria));});
    document.title=LT("app.title")!=="app.title"?LT("app.title"):"Avatar Wardrobe";
  }

  /* ---------- Small helpers ---------- */
  function api(path,options){return R.request(path,options);}
  function icon(id,cls){return '<svg class="i'+(cls?" "+cls:"")+'" aria-hidden="true"><use href="#'+id+'"/></svg>';}
  function spinner(){return '<svg class="i spin" viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="9" stroke-opacity=".25"/><path d="M21 12a9 9 0 0 0-9-9"/></svg>';}
  var activityLog=[],toastNode=null,toastWatch=null;
  function toastBox(){return toastNode||(toastNode=$("toasts"));}
  // A dialog covers the page and blocks clicks outside it, so messages live in the open dialog. They survive the
  // dialog painting itself again, and go back to the page when it closes.
  function placeToasts(){
    var top=Array.from(document.querySelectorAll("dialog[open]")).pop()||document.body,box=toastBox();
    if(box.parentNode===top)return;
    if(toastWatch)toastWatch.disconnect();
    top.appendChild(box);
    if(top!==document.body){toastWatch=toastWatch||new MutationObserver(placeToasts);toastWatch.observe(top,{childList:true});}
  }
  document.addEventListener("close",function(e){if(e.target.contains(toastBox()))placeToasts();},true);
  function toast(message,type,action){
    if(!message)return;
    var node=document.createElement("div");node.className="toast "+(type||"");node.textContent=message;
    if(action){
      var b=document.createElement("button");b.type="button";b.className="btn sm";b.textContent=action.label;b.onclick=function(){node.remove();action.act();};node.appendChild(b);
      // One action at a time: an older "Undo" would undo something else than the last step.
      toastBox().querySelectorAll(".toast.act").forEach(function(n){n.remove();});node.classList.add("act");
    }
    // A dialog covers the page; messages go on top of it.
    placeToasts();toastBox().appendChild(node);setTimeout(function(){node.remove();},type==="err"||action?8000:5000);
    activityLog.unshift({id:Date.now()+":"+activityLog.length,message:message,type:type||"",time:new Date().toLocaleTimeString([],{hour:"2-digit",minute:"2-digit"})});
    activityLog=activityLog.slice(0,30);if(!$("activityPop").hidden)paintActivity();
  }
  function busyButton(button,on){
    if(!button)return;
    if(on){if(button.dataset.busy)return false;button.dataset.busy="1";button._html=button.innerHTML;button.disabled=true;button.innerHTML=spinner()+"<span>"+button.textContent+"</span>";return true;}
    if(button.dataset.busy){button.innerHTML=button._html;delete button.dataset.busy;button.disabled=false;}
  }
  function stored(key,fallback){return R.stored(key,fallback);}
  function markItemUsed(id){
    if(!id)return;var key="wardrobeRecentItems:"+recentScope,list=recentItems().filter(function(x){return x!==id;});
    list.unshift(id);R.store(key,JSON.stringify(list.slice(0,200)));
  }
  function recentItems(){try{var v=JSON.parse(stored("wardrobeRecentItems:"+recentScope,"[]"));return Array.isArray(v)?v.filter(function(x){return typeof x==="string";}).slice(0,200):[];}catch(_){return [];}}
  function closeOnOutside(node,anchor,onClose){
    function handler(event){if(node.hidden){cleanup();return;}if(node.contains(event.target)||(anchor&&anchor.contains(event.target)))return;node.hidden=true;cleanup();if(onClose)onClose();}
    function cleanup(){document.removeEventListener("pointerdown",handler,true);}
    setTimeout(function(){document.addEventListener("pointerdown",handler,true);});
  }
  // A small anchored menu: items [{label, act, danger}] | "hr".
  var openMenuNode=null;
  function showMenu(anchor,items){
    closeMenu();
    var menu=document.createElement("div");menu.className="menu";menu.setAttribute("role","menu");
    items.forEach(function(item){
      if(item==="hr"){menu.appendChild(document.createElement("hr"));return;}
      var b=document.createElement("button");b.type="button";b.setAttribute("role","menuitem");b.textContent=item.label;if(item.danger)b.className="danger";
      b.onclick=function(){closeMenu();item.act();};menu.appendChild(b);
    });
    document.body.appendChild(menu);
    var r=anchor.getBoundingClientRect(),w=Math.max(220,menu.offsetWidth),left=Math.min(window.innerWidth-w-8,Math.max(8,r.right-w));
    var top=r.bottom+4;if(top+menu.offsetHeight>window.innerHeight-8)top=Math.max(8,r.top-menu.offsetHeight-4);
    menu.style.left=left+"px";menu.style.top=top+"px";openMenuNode=menu;
    var first=menu.querySelector("button");if(first)first.focus();
    closeOnOutside(menu,anchor,closeMenu);
  }
  function closeMenu(){if(openMenuNode){openMenuNode.remove();openMenuNode=null;}}

  /* ---------- Session state ---------- */
  var S=null,connected=false,unityBusy=false,contextKey="",catalogEpoch="",previewContext="",recentScope=location.origin;
  var multi=false,scope="common",workflowRevision=0,currentView="wardrobe";
  var picked=new Set((function(){try{var v=JSON.parse(stored("wardrobeV2.picked","[]"));return Array.isArray(v)?v:[];}catch(_){return [];}})()),batchAsked=false;
  function savePicked(){R.store("wardrobeV2.picked",JSON.stringify(Array.from(picked)));}
  var installed=[],installedFlight=null,installedSignature="",installedKey=null,installedAt=0,wornIndex=new Map();
  var detailCache=new Map();
  var stateFreshAt=0;
  function presets(){
    var list=(S&&S.workflowPresets)||[],names=null,gone=null,adds=null;
    outbox.forEach(function(e){
      if(!e.look||e.state==="failed"||(!ACTIVE[e.state]&&e.doneAt<stateFreshAt))return;
      if(e.look.rename){names=names||{};names[e.look.id]=e.look.rename;}
      if(e.look.del){gone=gone||{};gone[e.look.id]=1;}
      // A new Look shows at once under a stand-in id, then under Unity's id until the next state read.
      if(e.look.create){var id=ACTIVE[e.state]?e.look.id:e.result&&e.result.id;if(id&&!list.some(function(p){return p.id===id;})){adds=adds||[];adds.push({id:id,name:e.look.create});}}
    });
    if(!names&&!gone&&!adds)return list;
    return list.concat(adds||[]).filter(function(p){return !(gone&&gone[p.id]);}).map(function(p){return names&&names[p.id]?Object.assign({},p,{name:names[p.id]}):p;});
  }
  function lookName(id){if(id==="common")return T("sharedItems");var p=presets().find(function(x){return x.id===id;});return p?p.name:id;}
  function lookColor(id){
    if(id==="common")return {c:"white",alt:false};
    var i=presets().findIndex(function(x){return x.id===id;});if(i<0)i=0;
    return {c:TAPES[i%TAPES.length],alt:i>=TAPES.length};
  }
  function dotClass(id){var c=lookColor(id);return "ldot c-"+c.c+(c.alt?" alt":"");}
  // A Look's name with its color dot. (Called tape() since the first design; it is plain text now.)
  function tape(id,name){return '<span class="lname"><i class="'+dotClass(id)+'"></i><span>'+esc(name==null?lookName(id):name)+'</span></span>';}
  function chip(id){return '<i class="'+dotClass(id)+'"></i>';}
  function lookCounts(){var counts={};installed.forEach(function(it){if(it.removing)return;var k=multi?(it.target||"common"):"common";counts[k]=(counts[k]||0)+1;});return counts;}
  function lookRows(){return [{id:"common",name:T("sharedItems")}].concat(presets().map(function(p){return {id:p.id,name:p.name};}));}
  function notUploaded(id){
    if(id==="common"||!batchState)return false;
    var bp=(batchState.presets||[]).find(function(p){return p.id===id;});return !bp||!String(bp.blueprintId||"").trim();
  }
  function effectiveScope(){return multi?scope:"common";}
  function scopedItems(id){return installed.filter(function(it){return !multi||(it.target||"common")===id;});}
  // guid -> looks wearing it. Catalog marks come from here, so switching looks never refetches the catalog.
  function indexWorn(){
    wornIndex=new Map();
    installed.forEach(function(it){if(it.removing)return;var t=multi?(it.target||"common"):"common",set=wornIndex.get(it.guid);if(!set)wornIndex.set(it.guid,set=new Set());set.add(t);});
  }
  function wornLooks(f){
    var guids=Array.isArray(f.variantGuids)&&f.variantGuids.length?f.variantGuids:null;
    if(!guids)return f.installed?[effectiveScope()]:[];
    var set=new Set();guids.forEach(function(g){var t=wornIndex.get(g);if(t)t.forEach(function(x){set.add(x);});});
    var cur=effectiveScope();return Array.from(set).sort(function(a,b){return (b===cur)-(a===cur);});
  }
  function paintAccent(){
    var color=currentView==="wardrobe"&&multi&&scope!=="common"?"var(--t-"+lookColor(scope).c+")":"var(--t-white)";
    document.documentElement.style.setProperty("--accent",color);
  }

  /* ---------- Previews ---------- */
  var previewActivity={active:0,queued:0};
  var previews=new window.WardrobePreviews({text:LT,onActivity:function(value){previewActivity=value;},onUnavailable:function(node){
    if(!cat.hideEmpty||filterValue()==="all"||!node.closest(".grid"))return false;
    var card=node.closest(".card");if(card)card.hidden=true;return true;
  }});

  /* ---------- Outbox: every change shows at once, goes to Unity in order, and never blocks ---------- */
  // Unsent changes with the same key collapse into the newest. Busy, reloading or compiling
  // Unity is a status (quiet retry with back-off), not an error; only Unity's own "no" fails
  // an entry, which then stays in Activity and the panel with Retry.
  var outbox=[],outboxSeq=0,outboxTimer=0,outboxSending=null,outboxPaint=0,outboxIdle=[],afterTimer=0,afterCatalog=false;
  var ACTIVE={waiting:1,sending:1,applying:1};
  function outboxActive(){return outbox.filter(function(e){return ACTIVE[e.state];});}
  function outboxFailed(){return outbox.filter(function(e){return e.state==="failed"&&!e.dismissed;});}
  function enqueue(spec){
    if(spec.key)outbox.slice().forEach(function(old){if(old.key===spec.key&&old.state==="waiting"){outbox.splice(outbox.indexOf(old),1);}});
    var e=Object.assign({id:++outboxSeq,state:"waiting",attempts:0,at:Date.now(),nextAt:Date.now()+(spec.delay||0),error:"",retrying:"",avatar:S&&S.avatarInstanceId||0},spec);
    outbox.push(e);
    // History: keep the latest settled entries for Activity.
    var settled=outbox.filter(function(x){return !ACTIVE[x.state];});
    while(settled.length>30){var old=settled.shift();if(old.state!=="done"||old.doneAt<installedFreshAt)outbox.splice(outbox.indexOf(old),1);else break;}
    outboxChanged();pumpOutbox();return e;
  }
  function cancelEntry(id){
    var e=outbox.find(function(x){return x.id===id;});if(!e||e.state!=="waiting")return;
    outbox.splice(outbox.indexOf(e),1);if(e.onCancel)e.onCancel();outboxChanged();pumpOutbox();
  }
  function retryEntry(id){
    var e=outbox.find(function(x){return x.id===id;});if(!e||e.state!=="failed")return;
    e.state="waiting";e.error="";e.retrying="";e.attempts=0;e.nextAt=Date.now();outbox.splice(outbox.indexOf(e),1);outbox.push(e);
    if(e.onRetry)e.onRetry();outboxChanged();pumpOutbox();
  }
  function dismissEntry(id){var e=outbox.find(function(x){return x.id===id;});if(e){e.dismissed=true;outboxChanged();}}
  function pumpOutbox(){
    clearTimeout(outboxTimer);
    if(outboxSending)return;
    // Strict click order: a later change may depend on an earlier one.
    var next=outbox.find(function(e){return e.state==="waiting";});
    if(!next){if(!outboxActive().length){var w=outboxIdle;outboxIdle=[];w.forEach(function(fn){fn();});}return;}
    var wait=next.nextAt-Date.now();if(wait>0){outboxTimer=setTimeout(pumpOutbox,wait);return;}
    // A change to a Look that is still being created waits for Unity's id.
    var stand=missingLook(next);
    if(stand){
      var maker=outbox.find(function(x){return x.look&&x.look.create&&x.look.id===stand;});
      if(maker&&ACTIVE[maker.state])return;
      next.state="sending";failOrRetry(next,{message:T("lookNotCreated"),refused:true});pumpOutbox();return;
    }
    sendEntry(next);
  }
  // New Looks get a stand-in id ("new~N") so changes to them can queue before Unity answers.
  var newLookSeq=0,newLooks={},STAND_IN=/new~\d+/g,STAND_IN_ONE=/^new~\d+$/;
  function realLook(text){return String(text).replace(STAND_IN,function(t){return newLooks[t]||t;});}
  function entryUrl(e){return realLook(typeof e.url==="function"?e.url():e.url);}
  function missingLook(e){var m=entryUrl(e).match(STAND_IN);return m?m[0]:null;}
  // select: the page moves to the new Look at once, and Unity shows it as soon as it exists.
  function createLook(name,select,onDone){
    var stand="new~"+(++newLookSeq),previous=scope;
    var e=enqueue({label:T("createQ",name),look:{id:stand,create:name},shows:!!select,url:"/api/preset_save?name="+encodeURIComponent(name)+(select?"":"&select=0"),
      onDone:function(r){if(r.id)adoptLook(stand,String(r.id));if(onDone)onDone(r);loadBatchState(true);},
      onFail:function(){if(scope===stand)moveScope(previous);}});
    if(select)moveScope(stand);
    return e;
  }
  function uniqueLookName(base){
    var names=new Set(presets().map(function(p){return p.name.toLocaleLowerCase();})),name=base,n=1;
    while(names.has(name.toLocaleLowerCase()))name=base+" "+(++n);
    return name;
  }
  function adoptLook(stand,id){
    newLooks[stand]=id;
    outbox.forEach(function(e){
      if(e.effect&&e.effect.target===stand)e.effect.target=id;
      if(e.scope===stand)e.scope=id;
      if(e.look&&!e.look.create&&e.look.id===stand)e.look.id=id;
    });
    if(scope===stand){scope=id;workflowRevision++;}
    if(renaming&&renaming.id===stand)renaming.id=id;
    if(picked.delete(stand)){picked.add(id);savePicked();}
    if(includeWant[stand]){includeWant[id]=includeWant[stand];delete includeWant[stand];}
    if(item&&item.dest===stand){
      item.dest=id;var opt=$("itLook")&&Array.from($("itLook").options).find(function(o){return o.value===stand;});if(opt)opt.value=id;
      loadMemberships(true);
    }
  }
  function sendEntry(e){
    // A change belongs to the avatar it was made on; never apply it to another one.
    if(e.avatar&&S&&S.avatarInstanceId&&S.avatarInstanceId!==e.avatar){
      e.state="sending";failOrRetry(e,{message:T("avatarChanged"),refused:true});pumpOutbox();return;
    }
    outboxSending=e;e.state="sending";e.attempts++;outboxChanged();
    var url=entryUrl(e);
    function release(){if(outboxSending===e){outboxSending=null;pumpOutbox();}}
    api(url,{method:"POST",onAccepted:function(){if(e.state==="sending"){e.state="applying";outboxChanged();}release();}}).then(function(r){
      release();
      if(!r||!r.ok){var no=new Error(r&&r.message||T("failed"));no.refused=true;throw no;}
      e.state="done";e.doneAt=Date.now();e.result=r;e.retrying="";
      if(e.refresh==="catalog")afterCatalog=true;
      if(e.onDone)try{e.onDone(r);}catch(error){console.error(error);}
      outboxChanged();afterChanges();
    }).catch(function(error){release();failOrRetry(e,error);}).finally(pumpOutbox);
  }
  function transientError(error){
    if(!error||error.refused)return false;
    var m=String(error.message||"");
    if(error.code==="not-accepted"||error.code==="session-changed"||error.code==="no-avatar")return true;
    if([429,502,503,504].indexOf(error.status)>=0)return true;
    if(error.status===500&&/busy|queue is full/i.test(m))return true;
    if(error.name==="AbortError"||error.name==="TypeError")return true;
    return /did not start the command in time|try again shortly|stopped or reloaded|not running|Failed to fetch/i.test(m);
  }
  function failOrRetry(e,error){
    if(e.state!=="sending"&&e.state!=="applying")return;
    if(transientError(error)){
      e.state="waiting";e.retrying=error.code==="no-avatar"?T("chooseAvatar"):T("qWaiting");
      e.nextAt=Date.now()+Math.min(8000,400*Math.pow(2,Math.min(5,e.attempts-1)));
      outboxChanged();return;
    }
    e.state="failed";e.error=(error&&error.message)||T("failed");e.doneAt=Date.now();e.retrying="";
    if(e.onFail)try{e.onFail(error);}catch(_){}
    outboxChanged();
    toast(e.label+" · "+e.error,"err");
  }
  // Resolves once nothing is waiting or applying.
  function outboxSettled(){return outboxActive().length?new Promise(function(resolve){outboxIdle.push(resolve);}):Promise.resolve();}
  // After applied changes: one fresh worn list and state, and the catalog once the queue is idle.
  function afterChanges(){
    clearTimeout(afterTimer);
    afterTimer=setTimeout(function(){
      installedSignature="";loadInstalled(null,true);refreshState();
      if(afterCatalog&&!outboxActive().length){afterCatalog=false;detailCache.clear();loadCatalog(false,true);}
    },120);
  }
  // Repaints in the same task as the click, so the result is on screen in the next frame.
  function outboxChanged(){
    applyOverlay();
    if(outboxPaint)return;
    outboxPaint=1;
    try{
      indexWorn();paintWearing();paintRail();renderGrid();paintStatus();
      if(item&&item.v){paintActions();paintStripMarks();}
      if(!$("activityPop").hidden)paintActivity();
    }finally{outboxPaint=0;}
  }
  function entryState(e){
    return e.state==="failed"?(e.error||T("failed")):e.retrying?e.retrying:e.state==="waiting"?T("stQueued"):e.state==="done"?T("done"):T("stApplying");
  }
  function pendingFor(guid,target){
    return outbox.find(function(e){return ACTIVE[e.state]&&e.effect&&e.effect.guid===guid&&e.effect.target===target;})||null;
  }
  function lookPending(){return outbox.some(function(e){return ACTIVE[e.state]&&(e.key==="look"||e.shows);});}
  // The server's worn list plus queued wears/removes, so every view shows the result at once.
  var installedRaw=[],installedFreshAt=0,pendingFamilies=new Set();
  function applyOverlay(){
    var list=installedRaw.slice();pendingFamilies=new Set();
    outbox.forEach(function(e){
      var f=e.effect;if(!f||e.state==="failed")return;
      var pending=!!ACTIVE[e.state];
      // Applied and already in a worn list fetched afterwards: the server shows it.
      if(!pending&&e.doneAt<installedFreshAt)return;
      if(pending&&f.familyId)pendingFamilies.add(f.familyId);
      if(f.type==="wear"){
        if(f.replaceGuid){var old=findWorn(list,f.replaceGuid,f.target,f.replaceId);if(old)patchWorn(list,old,pending?{removing:true,qid:e.id}:null);}
        if(pending||!findWorn(list,f.guid,f.target))
          list.push({guid:f.guid,familyId:f.familyId,family:f.family,variant:f.variant,target:f.target,instanceId:"q"+e.id,path:"",setupWarning:"",queued:pending,qid:e.id});
      }else if(f.type==="remove"){
        var it=findWorn(list,f.guid,f.target,f.instanceId);if(it)patchWorn(list,it,pending?{removing:true,qid:e.id}:null);
      }
    });
    installed=list;
  }
  function findWorn(list,guid,target,instanceId){
    var same=list.filter(function(x){return x.guid===guid&&(multi?(x.target||"common"):"common")===(multi?target:"common")&&!x.removing;});
    if(instanceId!=null&&instanceId!==""){var exact=same.find(function(x){return String(x.instanceId)===String(instanceId);});if(exact)return exact;}
    return same[same.length-1]||null;
  }
  function patchWorn(list,it,patch){var i=list.indexOf(it);if(i<0)return;if(patch)list[i]=Object.assign({},it,patch);else list.splice(i,1);}
  function pendingOps(){return outboxActive().length;}

  /* ---------- State polling ---------- */
  var stateFlight=null,nextAutoIndexAt=0,indexAction=false;
  function refreshState(){
    if(stateFlight)return stateFlight;
    var revision=workflowRevision,startedAt=Date.now();
    stateFlight=api("/api/state",{method:"GET",timeout:30000}).then(function(s){
      if(!s||s.pending||s.ok===0)throw new Error("No state");
      if(!s.stale)stateFreshAt=Math.max(stateFreshAt,startedAt);
      var wasConnected=connected;
      connected=s.bridgeOnline!==false;unityBusy=false;S=s;
      R.setContext(s.session,s.avatarInstanceId);
      window.WardrobeUpdates.refresh(s.wardrobeVersion,LT);
      $("updDot").hidden=$("wardrobeUpdate")?$("wardrobeUpdate").hidden:!window.WardrobeUpdates.newer(updateLatest(),s.wardrobeVersion);
      window.WardrobeReporting.setVersion(s.wardrobeVersion);
      if(s.bridgeOnline===false&&wasConnected)toast(T("offline"),"err");
      // A Unity reload (new session) keeps object IDs: only a different avatar resets the page.
      var next=[s.avatarGuid,s.avatarName,s.avatarInstanceId||""].join("|");
      var avatarChanged=next!==contextKey,changed=avatarChanged||s.epoch!==catalogEpoch;
      if(avatarChanged){
        closeItem(true);closeFit(true);installedRaw=[];installed=[];installedSignature="";installedFlight=null;detailCache.clear();forgetMemberships();
        resetCatalog();
      }
      contextKey=next;catalogEpoch=s.epoch||"";
      var prevScope=effectiveScope();
      // A queued look switch, or an answer Unity gave from its last result, never overrides the look on screen.
      if(avatarChanged||(!lookPending()&&!s.stale&&revision===workflowRevision)){
        multi=s.wardrobeMode==="multi-avatar";
        scope=multi?(s.selectedPreset||"common"):"common";
        if(scope!=="common"&&!presets().some(function(p){return p.id===scope;}))scope="common";
      }
      if(multi&&(!batchAsked||avatarChanged)){batchAsked=true;loadBatchState(true);}
      warmGroups();
      var nextPreviews=[s.session||"",s.epoch||"",s.previewEpoch||0].join("|");
      if(nextPreviews!==previewContext){previewContext=nextPreviews;previews.reset(nextPreviews);previews.resume();}
      previews.refresh();
      if(changed){detailCache.clear();loadShops();loadCatalog(false,!avatarChanged&&cat.items.length>0);}
      else if(prevScope!==effectiveScope()){closeItem(true);scopeChanged();paintWearing();}
      if(s.dirty>0&&!s.indexing&&!indexAction&&Date.now()>=nextAutoIndexAt){nextAutoIndexAt=Date.now()+30000;startIndex(null,true);}
      if(indexAction&&!s.indexing&&Date.now()-indexAction>2500)indexAction=false;
      paintRail();paintStatus();paintEmpty();
      // The worn list is the heaviest read; the server stamps it so idle polls can skip it.
      if(s.installedKey==null||s.installedKey!==installedKey||Date.now()-installedAt>60000)loadInstalled(s.installedKey);
      if(!$("activityPop").hidden)paintActivity();
      return s;
    }).catch(function(error){
      if(connected&&error&&(error.status===503||error.name==="AbortError"))unityBusy=true;
      else{connected=false;unityBusy=false;}
      paintStatus();paintEmpty();
    }).finally(function(){stateFlight=null;});
    return stateFlight;
  }
  function updateLatest(){try{var c=JSON.parse(localStorage.getItem("wardrobe.vpm.update.v1"));return c&&c.latest||"";}catch(_){return "";}}
  function refreshAfterChange(reopen){
    detailCache.clear();installedSignature="";
    loadInstalled();loadCatalog(false,true);refreshState();
    if(reopen&&item&&item.d)openItem(item.d.id,item.v&&item.v.guid,item.instance);
  }
  var installedAgain=false;
  function loadInstalled(stamp,force){
    if(installedFlight){if(force)installedAgain=true;return installedFlight;}
    var expected=contextKey,startedAt=Date.now();
    installedFlight=api("/api/installed",{method:"GET",timeout:40000}).then(function(result){
      if(expected!==contextKey||!result||!Array.isArray(result.items))return;
      if(result.projectId)recentScope=result.projectId;
      installedKey=stamp==null?(S&&S.installedKey!=null?S.installedKey:null):stamp;installedAt=Date.now();
      // Only a list Unity computed after a change counts as showing that change.
      if(!result.stale)installedFreshAt=Math.max(installedFreshAt,startedAt);
      installedRaw=result.items;applyOverlay();
      var signature=JSON.stringify([installed,presets(),scope,multi,langCode,previewContext]);
      if(signature===installedSignature)return;
      installedSignature=signature;indexWorn();
      paintWearing();paintRail();renderGrid();
      if(item&&item.v){paintActions();paintStripMarks();}
    }).catch(function(){}).finally(function(){
      if(expected===contextKey)installedFlight=null;
      if(installedAgain){installedAgain=false;loadInstalled(null,true);}
    });
    return installedFlight;
  }
  function pingActive(on){
    if(on&&pageClosed)return Promise.resolve();
    var demand=on?previewDemand():null;
    return R.request("/api/active?on="+(on?"1":"0")+(on&&demand?"&grid="+encodeURIComponent(demand.guids)+"&visible="+encodeURIComponent(demand.visible):""),{timeout:5000,keepalive:!on||document.hidden}).catch(function(){});
  }
  var pollTimer=0,ticking=false,pageClosed=false;
  async function tick(){
    clearTimeout(pollTimer);if(ticking||pageClosed)return;ticking=true;
    try{await pingActive(true);if(!document.hidden)await refreshState();}
    finally{ticking=false;if(!pageClosed)pollTimer=setTimeout(tick,document.hidden?30000:5000);}
  }
  document.addEventListener("visibilitychange",function(){if(!document.hidden){previews.resume();}tick();});
  window.addEventListener("focus",function(){pingActive(true).then(function(){previews.resume();loadInstalled();});});
  window.addEventListener("pagehide",function(){pageClosed=true;pingActive(false);clearTimeout(pollTimer);if(cat.controller)cat.controller.abort();});
  window.addEventListener("pageshow",function(event){if(event.persisted){pageClosed=false;tick();}});
  // Only writes left over from an earlier Unity session report here; they go to Activity, not a toast.
  window.addEventListener("wardrobe-write-status",function(event){
    if(event.detail.error){activityLog.unshift({id:Date.now()+":w",message:event.detail.error,type:"err",time:new Date().toLocaleTimeString([],{hour:"2-digit",minute:"2-digit"})});activityLog=activityLog.slice(0,30);}
    paintStatus();
  });

  /* ---------- Top bar, look picker, Looks page ---------- */
  function paintRail(){
    var s=S||{};
    R.text($("avName"),s.avatarInstanceId?(s.avatarLabel||s.avatarName||"—"):T("chooseAvatar"));
    var sub=s.scenePath?s.scenePath.split("/").pop().replace(/\.unity$/i,""):"";
    R.text($("avSub"),[sub,s.sceneUnsaved?T("unsavedScene"):""].filter(Boolean).join(" · "));
    if(!multi&&currentView==="looks"){setView("wardrobe");return;}
    $("looksTab").hidden=!multi;R.text($("looksN"),multi&&presets().length?String(presets().length):"");
    var menuOn=stored("wardrobeV2.tool.menu","0")==="1",editorOn=stored("wardrobeV2.tool.editor","0")==="1",tool=currentView==="menu"||currentView==="editor";
    $("toolsBtn").hidden=!menuOn&&!editorOn&&!tool;
    R.text($("toolsLabel"),currentView==="menu"?T("menuLayout"):currentView==="editor"?T("avatarEditor"):T("tools"));
    document.querySelectorAll("#sections [data-view]").forEach(function(b){
      var on=b.dataset.view===currentView;b.classList.toggle("on",on);if(on)b.setAttribute("aria-current","page");else b.removeAttribute("aria-current");
    });
    $("toolsBtn").classList.toggle("on",tool);
    paintHead();
    if(!$("lookPop").hidden)paintLookPop();
    if(currentView==="looks")paintLooks();
    paintStrip();paintAccent();
  }
  $("toolsBtn").onclick=function(){
    var items=[];
    if(stored("wardrobeV2.tool.menu","0")==="1")items.push({label:T("menuLayout"),act:function(){setView("menu");}});
    if(stored("wardrobeV2.tool.editor","0")==="1")items.push({label:T("avatarEditor"),act:function(){setView("editor");}});
    if(items.length)showMenu(this,items);
  };
  // The Wearing panel's head: the current look (a picker in multi-look mode), its item count and upload state.
  function paintHead(){
    var id=effectiveScope(),n=scopedItems(id).filter(function(x){return !x.removing;}).length,pick=$("lookPick");
    pick.disabled=!multi;$("pickCaret").hidden=!multi;
    var html=multi?tape(id):'<strong>'+esc(T("wearing"))+'</strong>';
    if($("wearTitle")._html!==html){$("wearTitle")._html=html;$("wearTitle").innerHTML=html;}
    $("lookMore").hidden=!multi||id==="common";
    var saving=outbox.some(function(e){return ACTIVE[e.state]&&(e.key==="look"||(e.effect&&(multi?e.effect.target:"common")===id)||e.scope===id);});
    var parts=[];if(n)parts.push(esc(itemsText(n)));if(multi&&notUploaded(id))parts.push('<span class="warn-t">'+esc(T("notUploaded"))+'</span>');
    if(saving)parts.push('<span class="q-note">'+esc(T("qSaving"))+'</span>');
    var sub=$("wearSub"),subHtml=parts.join('<span aria-hidden="true">·</span>');
    if(sub._html!==subHtml){sub._html=subHtml;sub.innerHTML=subHtml;}sub.hidden=!subHtml;
  }
  $("lookMore").onclick=function(){lookMenu(this,effectiveScope());};
  $("lookPick").onclick=function(){
    var pop=$("lookPop"),btn=this;if(!multi)return;
    if(!pop.hidden){closeLookPop();return;}
    pop.hidden=false;btn.setAttribute("aria-expanded","true");$("lookFind").value="";paintLookPop();
    if(matchMedia("(hover:hover)").matches)$("lookFind").focus();
    closeOnOutside(pop,btn,function(){btn.setAttribute("aria-expanded","false");});
  };
  function closeLookPop(){$("lookPop").hidden=true;$("lookPick").setAttribute("aria-expanded","false");}
  function paintLookPop(){
    var q=$("lookFind").value.trim().toLowerCase(),counts=lookCounts(),cur=effectiveScope();
    var rows=lookRows().filter(function(r){return !q||r.name.toLowerCase().indexOf(q)>=0;});
    var list=$("lookOpts");
    R.reconcile(list,rows,function(r){return r.id;},function(){
      var b=document.createElement("button");b.type="button";b.className="opt";b.setAttribute("role","option");
      b.innerHTML='<i class="ldot"></i><span class="nm"></span><span class="pip" hidden></span><span class="n"></span>'+icon("i-check","ck");
      b.onclick=function(){closeLookPop();selectLook(b._id);};
      return b;
    },function(b,r){
      b._id=r.id;b.querySelector(".ldot").className=dotClass(r.id);
      R.text(b.querySelector(".nm"),r.name);R.text(b.querySelector(".n"),counts[r.id]?String(counts[r.id]):"");
      var fresh=notUploaded(r.id),pip=b.querySelector(".pip");pip.hidden=!fresh;pip.title=fresh?T("notUploaded"):"";
      b.setAttribute("aria-selected",String(r.id===cur));b.classList.toggle("shared",r.id==="common"&&!q);
    });
    var empty=list.querySelector(".empty-note");
    if(!rows.length&&!empty){empty=document.createElement("p");empty.className="empty-note sub";list.appendChild(empty);}
    if(empty){if(rows.length)empty.remove();else R.text(empty,T("noMatch"));}
  }
  $("lookFind").addEventListener("input",paintLookPop);
  $("lookFind").addEventListener("keydown",function(event){
    var first=$("lookOpts").querySelector(".opt");if(!first)return;
    if(event.key==="Enter"&&!event.isComposing){event.preventDefault();first.click();}
    else if(event.key==="ArrowDown"){event.preventDefault();first.focus();}
  });
  $("lookOpts").addEventListener("keydown",function(event){
    if(event.key!=="ArrowDown"&&event.key!=="ArrowUp")return;
    var opts=Array.from(this.querySelectorAll(".opt")),i=opts.indexOf(document.activeElement);if(i<0)return;
    event.preventDefault();
    if(event.key==="ArrowUp"&&i===0){$("lookFind").focus();return;}
    var next=opts[Math.min(opts.length-1,i+(event.key==="ArrowDown"?1:-1))];if(next)next.focus();
  });
  $("lookNew").onclick=function(){closeLookPop();newLook();};
  $("lookAllBtn").onclick=function(){closeLookPop();setView("looks");};

  // Looks page: a list (or square cards) of every look, and an inspector for the one picked.
  // A look's checkbox is its "include in upload" setting, saved in Unity, so it survives reloads.
  var looksLayout=stored("wardrobeV2.looksLayout","grid")==="list"?"list":"grid",looksQuery="",inspId="common",inspTab="items";
  var includeWant={},includeSeq=0,idDrafts={},idErrors={};
  function included(id){var w=includeWant[id];if(w)return w.on;var bp=batchPreset(realLook(id));return bp?!!bp.include:picked.has(id);}
  function pickedIds(){return presets().filter(function(p){return included(p.id);}).map(function(p){return p.id;});}
  // Unity's answer wins once it was read after the last change landed.
  function syncPicked(readAt){
    if(!batchState)return;
    Object.keys(includeWant).forEach(function(id){var w=includeWant[id];if(w.doneAt&&w.doneAt<readAt)delete includeWant[id];});
    (batchState.presets||[]).forEach(function(p){if(includeWant[p.id])return;if(p.include)picked.add(p.id);else picked.delete(p.id);});
    savePicked();
  }
  function setIncluded(ids,on){
    ids=ids.filter(function(id){return id!=="common"&&included(id)!==on;});
    if(!ids.length)return;
    var n=++includeSeq;
    ids.forEach(function(id){includeWant[id]={on:on,n:n};if(on)picked.add(id);else picked.delete(id);});
    // One write for any number of looks: Select all and Clear stay a single Unity change.
    enqueue({key:ids.length===1?"include:"+ids[0]:"",label:ids.length===1?T("includeQ",lookName(ids[0])):T("includeQ",T("selectedN",ids.length)),scope:ids.length===1?ids[0]:undefined,
      url:function(){var real=ids.map(realLook);return "/api/preset_include?"+(real.length===1?"id="+encodeURIComponent(real[0]):"ids="+encodeURIComponent(real.join("\n")))+"&include="+(on?1:0);},
      onDone:function(){ids.forEach(function(id){var bp=batchPreset(realLook(id));if(bp)bp.include=on?1:0;var w=includeWant[id];if(w&&w.n===n)w.doneAt=Date.now();});},
      onFail:function(){var lost=false;ids.forEach(function(id){var w=includeWant[id];if(w&&w.n===n){delete includeWant[id];lost=true;}});if(lost){syncPicked(0);paintLooks();}}});
    savePicked();paintLooks();
  }
  function lookCells(id){
    var seen=new Set(),guids=[];
    scopedItems(id).forEach(function(it){var k=it.familyId||it.guid;if(seen.has(k))return;seen.add(k);guids.push(it.guid);});
    if(guids.length<=4)return guids.concat(["","","",""]).slice(0,4);
    return guids.slice(0,3).concat(["+"+(guids.length-3)]);
  }
  // A look's picture: its photo, else what it wears (one item, or four in a square).
  function coverOf(id){var bp=id==="common"?null:batchPreset(realLook(id));return bp&&bp.cover?bp:null;}
  function photoImg(file,crop){return '<img class="crop" alt="" draggable="false" loading="lazy" data-cx="'+crop.cx+'" data-cy="'+crop.cy+'" data-zoom="'+crop.zoom+'" src="/api/look_photo?file='+encodeURIComponent(file)+'">';}
  function paintLookPic(node,id,root,cells){
    var bp=coverOf(id),sig;
    if(bp){
      sig=["photo",bp.cover,bp.coverX,bp.coverY,bp.coverZoom].join("|");if(node._pic===sig)return;
      node._pic=sig;node.classList.add("photo");node.classList.remove("bare");node.innerHTML=photoImg(bp.cover,{cx:bp.coverX,cy:bp.coverY,zoom:bp.coverZoom});bindCrops(node);return;
    }
    var list=lookCells(id);if(cells===1)list=list.slice(0,1);else if(cells==="row"&&list[0])list=list.filter(Boolean);sig=cells+"|"+list.join("|");if(node._pic===sig)return;
    node._pic=sig;node.innerHTML="";node.classList.remove("photo");node.classList.toggle("bare",!list[0]);
    if(!list[0]){node.innerHTML=icon("i-hanger","glyph");return;}
    list.forEach(function(g){
      var span=document.createElement("span");if(g.charAt(0)==="+"){span.className="more-n";span.textContent=g;}
      node.appendChild(span);if(g&&g.charAt(0)!=="+")previews.observe(span,g,{priority:2,root:root});
    });
  }
  function itemsText(n){return n===1?T("itemN"):T("itemsN",n);}
  function platformsOf(bp){return bp?[bp.win?"Windows":"",bp.and?"Android":"",bp.ios?"iOS":""].filter(Boolean):[];}
  function lookFacts(id){
    var bp=id==="common"?null:batchPreset(realLook(id)),plats=platformsOf(bp);
    return {bp:bp,platforms:id==="common"?"":bp?(plats.join(", ")||T("noPlatform")):"",
      status:id==="common"||!batchState?"":notUploaded(id)?T("notUploaded"):T("uploaded"),warn:id!=="common"&&!!batchState&&(notUploaded(id)||(bp&&!plats.length)),
      last:bp&&bp.lastUpload?bp.lastUpload:""};
  }
  function shownLooks(){
    var q=looksQuery.trim().toLocaleLowerCase();
    return lookRows().filter(function(r){return !q||r.name.toLocaleLowerCase().indexOf(q)>=0;});
  }
  // Picking a look anywhere shows it in Unity: the page, the scene and the inspector are always on the same one.
  function inspect(id){
    selectLook(id);
    if(innerWidth<=760)$("lookInsp").scrollIntoView({block:"start"});
  }
  function openInLibrary(id){selectLook(id);setView("wardrobe");}
  function paintLooks(){
    if(currentView!=="looks")return;
    inspId=effectiveScope();
    var rows=shownLooks(),counts=lookCounts(),cur=effectiveScope(),root=$("looksScroll"),list=looksLayout==="list";
    $("looksAsList").classList.toggle("on",list);$("looksAsGrid").classList.toggle("on",!list);
    $("looksAsList").setAttribute("aria-pressed",String(list));$("looksAsGrid").setAttribute("aria-pressed",String(!list));
    $("looksGrid").hidden=list||!rows.length;$("looksTable").hidden=!list||!rows.length;
    var empty=$("looksEmpty");empty.hidden=!!rows.length;R.text(empty,looksQuery.trim()?T("noLookMatch"):T("noLooks"));
    if(list)paintLookRows(rows,counts,cur,root);else paintLookCards(rows,counts,cur,root);
    var ids=pickedIds(),n=ids.length,total=presets().length;
    $("selbar").hidden=!n;R.text($("selN"),T("selectedN",n));
    var go=$("selUpload");R.text(go,n===1?T("uploadLook"):T("uploadLooks",n));go.disabled=!connected||!(S&&S.avatarInstanceId);$("selCopy").disabled=go.disabled;$("selPhotos").disabled=go.disabled||!!photoRun;
    var all=$("looksAllBox");all.checked=!!total&&n===total;all.indeterminate=n>0&&n<total;all.disabled=!total;
    paintInsp();
  }
  function paintLookRows(rows,counts,cur,root){
    R.reconcile($("looksRows"),rows,function(r){return r.id;},function(){
      var tr=document.createElement("tr");
      tr.innerHTML='<td class="c-ck"><input type="checkbox"></td><td class="c-name"><button type="button" class="lk-name"><span class="thumb-s"></span><span class="lk-copy"><span class="lk-nm"></span><span class="lk-sub sub"></span></span></button></td><td class="c-n"></td><td class="c-pl"></td><td class="c-st"></td><td class="c-last"></td><td class="c-act"><button type="button" class="btn btn-ghost icon-btn sm lk-more">'+icon("i-more")+'</button></td>';
      tr.querySelector("input").onchange=function(){setIncluded([tr._id],this.checked);};
      tr.querySelector(".lk-name").onclick=function(){inspect(tr._id);};
      tr.onclick=function(event){if(event.target.closest("input,button"))return;inspect(tr._id);};
      tr.ondblclick=function(event){if(event.target.closest("input,.lk-more"))return;openInLibrary(tr._id);};
      var more=tr.querySelector(".lk-more");more.onclick=function(){lookMenu(more,tr._id);};
      tr.oncontextmenu=function(event){if(tr._id==="common")return;event.preventDefault();lookMenu(more,tr._id);};
      return tr;
    },function(tr,r){
      tr._id=r.id;var common=r.id==="common",f=lookFacts(r.id),box=tr.querySelector("input");
      box.hidden=common;box.checked=!common&&included(r.id);box.setAttribute("aria-label",r.name);
      tr.classList.toggle("sel",r.id===inspId);tr.classList.toggle("picked",!common&&included(r.id));
      var nm=tr.querySelector(".lk-nm"),html=tape(r.id,r.name);
      if(nm._html!==html){nm._html=html;nm.innerHTML=html;}
      tr.querySelector(".lk-name").setAttribute("aria-pressed",String(r.id===inspId));
      paintLookPic(tr.querySelector(".thumb-s"),r.id,root,1);
      // Phones show items and status under the name instead of in their own columns.
      var subLine=tr.querySelector(".lk-sub");R.text(subLine,[itemsText(counts[r.id]||0),f.status].filter(Boolean).join(" · "));subLine.classList.toggle("warn-t",f.warn);
      R.text(tr.querySelector(".c-n"),String(counts[r.id]||0));
      R.text(tr.querySelector(".c-pl"),f.platforms||"—");
      var st=tr.querySelector(".c-st");R.text(st,f.status||"—");st.classList.toggle("warn-t",f.warn);
      R.text(tr.querySelector(".c-last"),f.last||"—");
      var more=tr.querySelector(".lk-more");more.hidden=common;more.setAttribute("aria-label",T("more"));
    });
  }
  function paintLookCards(rows,counts,cur,root){
    R.reconcile($("looksGrid"),rows,function(r){return r.id;},function(){
      var d=document.createElement("div");d.className="look";d.setAttribute("role","listitem");
      d.innerHTML='<button type="button" class="mosaic"></button><label class="ck"><input type="checkbox"></label>'+
        '<div class="look-foot"><i class="ldot"></i><span class="nm"></span><span class="n"></span><button type="button" class="btn btn-ghost icon-btn sm lk-more">'+icon("i-more")+'</button></div><div class="look-meta"></div>';
      d.querySelector(".mosaic").onclick=function(){inspect(d._id);};
      d.querySelector(".mosaic").ondblclick=function(){openInLibrary(d._id);};
      d.querySelector("input").onchange=function(){setIncluded([d._id],this.checked);};
      var more=d.querySelector(".lk-more");more.onclick=function(){lookMenu(more,d._id);};
      d.oncontextmenu=function(event){if(d._id==="common")return;event.preventDefault();lookMenu(more,d._id);};
      return d;
    },function(d,r){
      d._id=r.id;var common=r.id==="common";
      var mosaic=d.querySelector(".mosaic");mosaic.setAttribute("aria-label",r.name);mosaic.setAttribute("aria-pressed",String(r.id===inspId));
      paintLookPic(mosaic,r.id,root,4);
      var label=d.querySelector(".ck"),box=label.querySelector("input");label.hidden=common;box.checked=!common&&included(r.id);box.setAttribute("aria-label",r.name);
      d.className="look "+dotClass(r.id).replace("ldot","").trim()+(!common&&included(r.id)?" picked":"")+(r.id===inspId?" sel":"");
      d.querySelector(".ldot").className=dotClass(r.id);R.text(d.querySelector(".nm"),r.name);
      R.text(d.querySelector(".n"),counts[r.id]?String(counts[r.id]):"");
      var more=d.querySelector(".lk-more");more.hidden=common;more.setAttribute("aria-label",T("more"));
      var meta=(notUploaded(r.id)?'<span class="warn-t">'+esc(T("notUploaded"))+'</span>':'');
      var m=d.querySelector(".look-meta");if(m._html!==meta){m._html=meta;m.innerHTML=meta;}
    });
  }

  /* Inspector: what the picked look wears, its menu groups, and its upload settings. */
  var ID_RE=/^avtr_[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
  function paintInsp(){
    var box=$("lookInsp"),id=inspId,common=id==="common",f=lookFacts(id),items=scopedItems(id);
    if(box._id!==id){box._id=id;box.innerHTML='<div class="insp-head"></div><div class="insp-photo"></div><div class="insp-acts"></div><div class="insp-up"></div><div class="tabs insp-tabs" role="tablist"></div><div class="insp-body"></div>';box.scrollTop=0;}
    // Head: name, facts, menu.
    var meta=[itemsText(items.length)].concat(common?[]:[f.platforms,f.status].filter(Boolean));
    var head='<div class="insp-title"><h2>'+tape(id)+'</h2>'+(common?'':'<button type="button" class="btn btn-ghost icon-btn sm" data-a="menu" aria-label="'+esc(T("more"))+'">'+icon("i-more")+'</button>')+'</div>'+
      '<p class="sub">'+meta.map(function(t){return esc(t);}).join(" · ")+'</p>';
    if(!renaming)setHtml(box.querySelector(".insp-head"),head);
    paintPhotoBlock(box.querySelector(".insp-photo"),id);
    var acts=(common?'':'<button type="button" class="btn btn-primary" data-a="upload"'+(!connected||!(S&&S.avatarInstanceId)?" disabled":"")+'>'+esc(T("uploadLook"))+'</button>')+
      '<button type="button" class="btn" data-a="library">'+icon("i-plus")+esc(T("addItems"))+'</button>'+(common?'':'<button type="button" class="btn" data-a="play">'+esc(LT("ui.test.in.play.mode"))+'</button>');
    setHtml(box.querySelector(".insp-acts"),acts);
    paintInspUpload(box.querySelector(".insp-up"),id,f);
    // Tabs: Items · Menu groups.
    var groups=cachedGroups(id);
    if(!groups&&S&&S.avatarInstanceId&&!box._groupFlight){box._groupFlight=true;fetchGroups(id).catch(function(){}).then(function(){box._groupFlight=false;if(inspId===id)paintInsp();});}
    var tabs=[["items",T("tabItems"),items.length],["groups",T("menuGroups"),groups?groups.length:""]];
    setHtml(box.querySelector(".insp-tabs"),tabs.map(function(t){return '<button type="button" role="tab" class="tab'+(inspTab===t[0]?" on":"")+'" aria-selected="'+(inspTab===t[0])+'" data-tab="'+t[0]+'">'+esc(t[1])+(t[2]!==""?'<span class="c">'+t[2]+'</span>':'')+'</button>';}).join(""));
    var body=box.querySelector(".insp-body");
    if(inspTab==="groups")paintInspGroups(body,id,groups);else paintInspItems(body,id,items,groups);
  }
  function setHtml(node,html){if(node._html!==html){node._html=html;node.innerHTML=html;}}
  function paintInspUpload(node,id,f){
    if(id==="common"){setHtml(node,"");node.hidden=true;return;}
    node.hidden=false;var bp=f.bp;
    // Never repaint under the person typing an ID.
    if(node.contains(document.activeElement)&&document.activeElement.tagName==="INPUT"&&document.activeElement.type==="text")return;
    var draft=Object.prototype.hasOwnProperty.call(idDrafts,id)?idDrafts[id]:(bp?String(bp.blueprintId||""):"");
    var html='<div class="insp-row"><span class="lbl">'+esc(T("colPlatforms"))+'</span><div class="plats">'+
      [["win","Windows"],["and","Android"],["ios","iOS"]].map(function(p){return '<label class="chk"><input type="checkbox" data-plat="'+p[0]+'"'+(bp&&bp[p[0]]?" checked":"")+(bp?"":" disabled")+'><span>'+p[1]+'</span></label>';}).join("")+'</div></div>'+
      '<div class="insp-row"><label class="lbl" for="inspId">'+esc(T("avatarId"))+'</label><div class="idrow"><input type="text" id="inspId" spellcheck="false" autocomplete="off" placeholder="'+esc(T("idPlaceholder"))+'" value="'+esc(draft)+'"'+(bp?"":" disabled")+'>'+
      '<button type="button" class="btn sm" data-a="saveid"'+(bp&&draft.trim()!==String(bp.blueprintId||"").trim()?"":" disabled")+'>'+esc(T("save"))+'</button></div></div>'+
      (idErrors[id]?'<p class="sub warn-t insp-err" role="status">'+esc(idErrors[id])+'</p>':'')+linkHtml(bp);
    setHtml(node,html);
  }
  function groupOf(groups,path){var g=(groups||[]).find(function(x){return (x.paths||[]).indexOf(path)>=0;});return g?g.id:"";}
  function paintInspItems(body,id,items,groups){
    if(!items.length){setHtml(body,'<p class="empty-note">'+esc(T("noItemsLook"))+'</p>');return;}
    var list=body.querySelector(".insp-items");
    if(!list){body.innerHTML='<div class="insp-items"></div>';body._html=null;list=body.querySelector(".insp-items");}
    R.reconcile(list,items,function(it){return it.guid+"|"+it.instanceId+"|"+(it.path||"");},function(){
      var row=document.createElement("div");row.className="insp-item";
      row.innerHTML='<button type="button" class="worn"><span class="thumb-s"></span><span class="worn-copy"><span class="t"></span><span class="s"></span></span></button><select class="grp"></select><button type="button" class="btn btn-ghost icon-btn sm it-more">'+icon("i-more")+'</button>';
      row.querySelector(".worn").onclick=function(){var it=row._it;selectLook(id);openItem(it.familyId,it.guid,it);};
      row.querySelector(".grp").onchange=function(){assignGroup(id,row._it,this.value);};
      var more=row.querySelector(".it-more");
      more.onclick=function(){var it=row._it;showMenu(more,[{label:T("locate"),act:function(){api("/api/batch_ping_object?guid="+encodeURIComponent(it.guid)).catch(function(){});}},"hr",{label:LT("detail.remove"),danger:true,act:function(){removeFromLook(id,it);}}]);};
      return row;
    },function(row,it){
      row._it=it;var variant=it.variant&&it.variant.toLowerCase()!=="default"?it.variant:LT("variant.default");
      R.text(row.querySelector(".t"),it.family);
      var q=it.queued?T("qWear"):it.removing?T("qRemove"):"",sub=row.querySelector(".s");
      R.text(sub,q||(it.setupWarning||variant));sub.classList.toggle("warn-t",!q&&!!it.setupWarning);
      row.classList.toggle("queued",!!it.queued);row.classList.toggle("removing",!!it.removing);
      var sel=row.querySelector(".grp"),opts=groups?[["",T("noGroup")]].concat(groups.map(function(g){return [g.id,g.name];})):[],sig=JSON.stringify(opts);
      if(sel._sig!==sig){sel._sig=sig;sel.innerHTML=opts.map(function(o){return '<option value="'+esc(o[0])+'">'+esc(o[1])+'</option>';}).join("");}
      sel.hidden=!groups||!groups.length;sel.disabled=!!it.queued||!!it.removing||!it.path;sel.value=groupOf(groups,it.path);
      sel.setAttribute("aria-label",LT("detail.menuGroup")+" · "+it.family);
      row.querySelector(".it-more").setAttribute("aria-label",T("more")+" · "+it.family);
      previews.observe(row.querySelector(".thumb-s"),it.guid,{priority:2,root:$("lookInsp")});
    });
  }
  function paintInspGroups(body,id,groups){
    if(!groups){setHtml(body,'<p class="empty-note">'+spinner()+'</p>');return;}
    var html='<div class="insp-groups">'+groups.map(function(g){
      return '<div class="insp-group"><span class="nm">'+esc(g.name)+'</span><span class="sub">'+esc(T("groupItemsN",(g.paths||[]).length))+'</span><button type="button" class="btn btn-ghost icon-btn sm" data-group="'+esc(g.id)+'" aria-label="'+esc(T("more")+" · "+g.name)+'">'+icon("i-more")+'</button></div>';
    }).join("")+'</div><button type="button" class="btn btn-ghost" data-a="newgroup">'+icon("i-plus")+'<span>'+esc(T("newGroup"))+'</span></button>';
    setHtml(body,html);
  }
  function groupEntry(id,spec){
    var look=realLook(id);
    spec.scope=id;spec.grpLook=id;
    var done=spec.onDone;
    spec.onDone=function(r){if(done)done(r);
      // Unity's list is authoritative once no other group change for this look is waiting.
      if(r&&Array.isArray(r.groups)&&!outbox.some(function(e){return e.grpLook===id&&ACTIVE[e.state];}))groupCache.set(realLook(id),r.groups);
      installedSignature="";if(inspId===id)paintInsp();};
    spec.onFail=function(){groupCache.delete(realLook(id));if(inspId===id)paintInsp();};
    spec.url=(function(u){return function(){return realLook(u);};})("/api/menu_groups?id="+encodeURIComponent(id)+spec.query);
    delete spec.query;
    enqueue(spec);
    if(inspId===id)paintInsp();
  }
  function assignGroup(id,it,gid){
    var gs=cachedGroups(id);
    if(gs)gs.forEach(function(g){g.paths=(g.paths||[]).filter(function(p){return p!==it.path;});if(g.id===gid)g.paths=g.paths.concat([it.path]);});
    groupEntry(id,{key:"grpa:"+id+":"+it.path,label:T("groupAssignQ",it.family),query:"&op=assign&group="+encodeURIComponent(gid)+"&item="+encodeURIComponent(it.path)+"&guid="+encodeURIComponent(it.guid)});
  }
  function groupMenu(anchor,id,gid){
    var gs=cachedGroups(id)||[],g=gs.find(function(x){return x.id===gid;});if(!g)return;
    showMenu(anchor,[{label:T("rename"),act:function(){
      var name=prompt(T("groupName"),g.name);if(name==null||!name.trim())return;name=name.trim();
      var old=g.name;g.name=name;
      groupEntry(id,{key:"grpr:"+gid,label:T("renameGroupQ",old),query:"&op=save&group="+encodeURIComponent(gid)+"&name="+encodeURIComponent(name)});
    }},"hr",{label:T("del"),danger:true,act:function(){
      if(!confirm(T("deleteGroup",g.name)))return;
      gs.splice(gs.indexOf(g),1);
      groupEntry(id,{label:T("deleteGroupQ",g.name),query:"&op=delete&group="+encodeURIComponent(gid)});
    }}]);
  }
  function newLookGroup(id){
    var name=prompt(T("groupName"));if(name==null||!name.trim())return;name=name.trim();
    groupEntry(id,{label:T("groupQ",name),query:"&op=save&name="+encodeURIComponent(name),
      onDone:function(r){var gs=cachedGroups(id);if(r&&r.id&&gs&&!gs.some(function(x){return x.id===r.id;}))gs.push({id:r.id,name:name,paths:[]});}});
  }
  function removeFromLook(id,it){
    if(!confirm(T("removeConfirm",it.family,lookName(id))))return;
    enqueue({label:T("actRemove",it.family),refresh:"catalog",
      effect:{type:"remove",guid:it.guid,familyId:it.familyId,target:id,instanceId:String(it.instanceId||"")},
      url:"/api/preset_remove_item?guid="+encodeURIComponent(it.guid)+"&target="+encodeURIComponent(id)+"&item="+encodeURIComponent(it.path||"")+"&instanceId="+encodeURIComponent(it.instanceId||"")+"&latest=1",
      onDone:function(){refreshMemberships(it.guid,id);}});
  }
  function savePlatforms(id){
    var bp=batchPreset(realLook(id)),box=$("lookInsp");if(!bp)return;
    var v={};box.querySelectorAll("[data-plat]").forEach(function(c){v[c.dataset.plat]=c.checked?1:0;});
    var before={win:bp.win,and:bp.and,ios:bp.ios};Object.assign(bp,v);
    enqueue({key:"plat:"+id,label:T("platformsQ",lookName(id)),scope:id,
      url:"/api/batch_preset_config?id="+encodeURIComponent(realLook(id))+"&win="+v.win+"&and="+v.and+"&ios="+v.ios,
      onFail:function(){Object.assign(bp,before);paintLooks();}});
    paintLooks();
  }
  function saveAvatarId(id){
    var bp=batchPreset(realLook(id)),input=$("inspId");if(!bp||!input)return;
    var value=input.value.trim();
    if(value&&!ID_RE.test(value)){idErrors[id]=T("invalidId");input.blur();paintInsp();return;}
    delete idErrors[id];delete idDrafts[id];
    var before=bp.blueprintId;bp.blueprintId=value;input.blur();
    enqueue({key:"bp:"+id,label:T("idQ",lookName(id)),scope:id,
      url:"/api/batch_preset_config?id="+encodeURIComponent(realLook(id))+"&blueprint="+encodeURIComponent(value),
      onFail:function(){bp.blueprintId=before;paintLooks();}});
    paintLooks();
  }
  (function wireInsp(){
    var box=$("lookInsp");
    box.addEventListener("click",function(event){
      var b=event.target.closest("[data-a],[data-tab],[data-group]");if(!b||b.disabled)return;var id=inspId;
      if(b.dataset.tab){inspTab=b.dataset.tab;paintInsp();return;}
      if(b.dataset.group){groupMenu(b,id,b.dataset.group);return;}
      var a=b.dataset.a;
      if(a==="menu")lookMenu(b,id);
      else if(a==="library")openInLibrary(id);
      else if(a==="separate")separateLook(id);
      else if(a==="linkyes")linkLooks([id],"suggested");
      else if(a==="linkno")linkLooks([id],"");
      else if(a==="play")playTest(id);
      else if(a==="upload"){if(upload.running){openUpload(null);return;}openUpload([realLook(id)]);}
      else if(a==="saveid")saveAvatarId(id);
      else if(a==="newgroup")newLookGroup(id);
    });
    box.addEventListener("change",function(event){if(event.target.matches("[data-plat]"))savePlatforms(inspId);});
    box.addEventListener("input",function(event){
      if(event.target.id!=="inspId")return;var id=inspId,bp=batchPreset(realLook(id)),v=event.target.value;
      if(bp&&v===String(bp.blueprintId||""))delete idDrafts[id];else idDrafts[id]=v;
      delete idErrors[id];var err=box.querySelector(".insp-err");if(err)err.remove();
      var save=box.querySelector("[data-a=saveid]");if(save)save.disabled=!bp||v.trim()===String(bp.blueprintId||"").trim();
    });
    box.addEventListener("keydown",function(event){if(event.target.id==="inspId"&&event.key==="Enter"){event.preventDefault();saveAvatarId(inspId);}});
    box.addEventListener("focusout",function(){setTimeout(function(){if(!box.contains(document.activeElement)){var up=box.querySelector(".insp-up");if(up)up._html=null;paintInsp();}},0);});
  })();
  $("looksFind").oninput=function(){looksQuery=this.value;paintLooks();};
  // Look size: one slider, remembered per layout. Cards set their smallest column width;
  // list rows set their preview size (the row grows with it).
  var LOOK_SIZE={grid:{min:140,max:360,step:10,def:200,css:"--look-min"},list:{min:28,max:96,step:4,def:36,css:"--look-thumb"}};
  function lookSize(layout){var c=LOOK_SIZE[layout],v=parseInt(stored("wardrobeV2.lookSize."+layout,String(c.def)),10);return Math.max(c.min,Math.min(c.max,v||c.def));}
  function applyLookSize(layout,value){document.documentElement.style.setProperty(LOOK_SIZE[layout].css,value+"px");}
  function paintLookSize(){
    var c=LOOK_SIZE[looksLayout],slider=$("lookSize");
    slider.min=c.min;slider.max=c.max;slider.step=c.step;slider.value=lookSize(looksLayout);
  }
  applyLookSize("grid",lookSize("grid"));applyLookSize("list",lookSize("list"));
  $("lookSize").oninput=function(){applyLookSize(looksLayout,+this.value);};
  $("lookSize").onchange=function(){R.store("wardrobeV2.lookSize."+looksLayout,String(+this.value));};
  $("looksAsList").onclick=function(){looksLayout="list";R.store("wardrobeV2.looksLayout","list");paintLookSize();paintLooks();};
  $("looksAsGrid").onclick=function(){looksLayout="grid";R.store("wardrobeV2.looksLayout","grid");paintLookSize();paintLooks();};
  paintLookSize();
  $("looksAllBox").onchange=function(){var ids=presets().map(function(p){return p.id;});setIncluded(ids,this.checked);};
  $("selClear").onclick=function(){setIncluded(pickedIds(),false);};
  $("selUpload").onclick=function(){
    if(upload.running){openUpload(null);return;}
    openUpload(pickedIds().map(realLook));
  };
  $("selCopy").onclick=function(){openCopy(pickedIds());};
  $("selPhotos").onclick=function(){takePhotos(pickedIds());};
  function paintStatus(){
    var s=S||{},dot=$("statusDot"),active=outboxActive(),pending=active.length||Math.min(1,R.pendingWrites()),failed=outboxFailed().length,
      waiting=active.some(function(e){return e.retrying;});
    var text,cls="";
    if(!connected&&S){text=T("offline");cls="off";}
    else if(!S){text=T("connecting");cls="busy";}
    else if(unityBusy){text=T("unityBusy");cls="busy";}
    else if(s.indexing){text=s.total?T("indexing",(s.done||0).toLocaleString(),s.total.toLocaleString()):LT("index.discovery");cls="work";}
    else if(upload.running){text=T("uploadingN",Math.min((upload.q.index||0)+1,upload.q.total||1),upload.q.total||1);cls="work";}
    else if(photoRun){text=T("photosN",photoRun.at||1,photoRun.total);cls="work";}
    else if(waiting){text=T("qWaiting");cls="busy";}
    else if(pending){text=T("savingN",pending);cls="work";}
    else text=T("synced");
    if(failed){text+=" · "+T("failedN",failed);cls=cls||"busy";}
    dot.className="dot "+cls;R.text($("statusText"),text);
  }
  // Moves the page to a look without telling Unity (Unity is already on its way there).
  function moveScope(id){if(id===scope)return;scope=id;workflowRevision++;paintRail();paintWearing();scopeChanged();}
  function selectLook(id){
    if(currentView!=="wardrobe"&&currentView!=="looks")setView("wardrobe");
    if(id===scope){paintRail();return;}
    var previous=scope;closeItem(true);moveScope(id);
    // Clicking through looks sends only the last one.
    enqueue({key:"look",label:T("switchLook",lookName(id)),delay:120,url:"/api/workflow?selected="+encodeURIComponent(id),
      onFail:function(){if(scope===id&&!lookPending())moveScope(previous);}});
  }
  function stepLook(by){
    var list=presets();if(!multi||!list.length)return;
    var at=list.findIndex(function(p){return p.id===scope;});
    selectLook(list[at<0?(by>0?0:list.length-1):(at+by+list.length)%list.length].id);
  }

  /* Look strip: every look as a picture above the catalog. Click to show it in Unity; drop an item on one to wear it there. */
  var dragItem=null;
  function paintStrip(){
    $("lookStrip").hidden=!multi||!(S&&S.avatarInstanceId);if($("lookStrip").hidden||currentView!=="wardrobe")return;
    var list=$("stripList"),cur=effectiveScope();
    R.reconcile(list,lookRows(),function(r){return r.id;},function(){
      var b=document.createElement("button");b.type="button";b.className="st-look";b.setAttribute("role","option");
      b.innerHTML='<span class="st-pic"></span><span class="st-nm"><i class="ldot"></i><span class="nm"></span></span>';
      b.onclick=function(){selectLook(b._id);};
      b.oncontextmenu=function(e){if(b._id==="common")return;e.preventDefault();lookMenu(b,b._id);};
      return b;
    },function(b,r){
      b._id=r.id;b.title=r.name;b.querySelector(".ldot").className=dotClass(r.id);R.text(b.querySelector(".nm"),r.name);
      b.className="st-look "+dotClass(r.id).replace("ldot","").trim();b.setAttribute("aria-selected",String(r.id===cur));b.tabIndex=r.id===cur?0:-1;
      paintLookPic(b.querySelector(".st-pic"),r.id,list,1);
    });
    $("stripPrev").parentNode.hidden=presets().length<2;
    if(list._cur!==cur){
      var first=list._cur==null,on=list.querySelector('[aria-selected="true"]');list._cur=cur;
      if(on)list.scrollTo({left:on.offsetLeft-(list.clientWidth-on.offsetWidth)/2,behavior:first||matchMedia("(prefers-reduced-motion:reduce)").matches?"auto":"smooth"});
    }
    stripCue();
  }
  function stripCue(){var l=$("stripList");l.classList.toggle("more-l",l.scrollLeft>4);l.classList.toggle("more-r",l.scrollLeft+l.clientWidth<l.scrollWidth-4);}
  $("stripList").addEventListener("scroll",stripCue,{passive:true});
  new ResizeObserver(stripCue).observe($("stripList"));
  $("stripList").addEventListener("wheel",function(e){if(Math.abs(e.deltaY)<=Math.abs(e.deltaX)||this.scrollWidth<=this.clientWidth)return;e.preventDefault();this.scrollLeft+=e.deltaY;},{passive:false});
  $("stripList").addEventListener("keydown",function(e){
    var by={ArrowRight:1,ArrowLeft:-1}[e.key];if(!by)return;e.preventDefault();
    var all=Array.from(this.children),next=all[all.indexOf(document.activeElement)+by];if(next){selectLook(next._id);next.focus({preventScroll:true});}
  });
  $("stripPrev").onclick=function(){stepLook(-1);};$("stripNext").onclick=function(){stepLook(1);};$("stripNew").onclick=function(){newLook();};
  (function wireDrop(){
    function targetOf(e){
      if(!dragItem)return null;
      var tile=e.target.closest(".st-look");if(tile)return {node:tile,id:tile._id};
      var add=e.target.closest("#stripNew");if(add)return {node:add,id:"new"};
      var panel=e.target.closest("#wearingPanel");return panel?{node:panel,id:effectiveScope()}:null;
    }
    var hot=null;function heat(node){if(hot===node)return;if(hot)hot.classList.remove("drop");hot=node;if(hot)hot.classList.add("drop");}
    document.addEventListener("dragover",function(e){var t=targetOf(e);heat(t&&t.node);if(t){e.preventDefault();e.dataTransfer.dropEffect="copy";}});
    document.addEventListener("drop",function(e){
      var t=targetOf(e),f=dragItem;if(!t)return;e.preventDefault();heat(null);
      if(t.id==="new")wearRowNew(f);else wearRow(f,t.id);
    });
    document.addEventListener("dragend",function(){dragItem=null;heat(null);document.body.classList.remove("dragging-item");});
  })();

  /* Renaming happens where the name is shown. */
  var renaming=null;
  function startRename(id){
    if(renaming)renaming.finish(true);
    var looks=currentView==="looks",host=looks?$("lookInsp").querySelector(".insp-title h2"):$("lookPick");if(!host)return;
    var input=document.createElement("input");input.type="text";input.className="name-edit";input.maxLength=80;input.value=lookName(id);input.setAttribute("aria-label",T("nameLook"));
    host.hidden=true;host.parentNode.insertBefore(input,host);
    var state=renaming={id:id,finish:function(save){
      if(renaming!==state)return;renaming=null;var name=input.value.trim();input.remove();host.hidden=false;
      if(save&&name&&name!==lookName(state.id))renameLook(state.id,name);
      var head=$("lookInsp").querySelector(".insp-head");if(head)head._html=null;paintRail();
    }};
    input.onkeydown=function(e){if(e.isComposing)return;if(e.key==="Enter"){e.preventDefault();state.finish(true);}else if(e.key==="Escape"){e.preventDefault();e.stopPropagation();state.finish(false);}};
    input.onblur=function(){state.finish(true);};
    input.focus();input.select();
  }
  function renameLook(id,name){
    enqueue({key:"rename:"+id,label:T("renameQ",lookName(id)),look:{id:id,rename:name},scope:id,
      url:"/api/preset_save?id="+encodeURIComponent(id)+"&name="+encodeURIComponent(name),onDone:function(){refreshState();loadBatchState(true);}});
  }
  // The catalog list depends on the avatar, not the Look; only the "Worn" filter is per Look.
  // Switching looks repaints the marks and outlines in place: no refetch, no reorder, no scroll jump.
  function scopeChanged(){
    indexWorn();warmGroups();
    if(cat.show==="installed"){loadCatalog();return;}
    detailCache.clear();renderGrid();
  }
  // Made and shown at once; the name is ready to type over.
  function newLook(){inspTab="items";var e=createLook(uniqueLookName(T("newLook")),true);startRename(e.look.id);}
  $("newLook").onclick=function(){newLook();};
  document.querySelectorAll("#sections [data-view]").forEach(function(b){b.onclick=function(){setView(b.dataset.view);};});

  // Avatar switcher
  $("avatarSwitch").onclick=function(){
    var pop=$("avatarPop");if(!pop.hidden){pop.hidden=true;this.setAttribute("aria-expanded","false");return;}
    var targets=(S&&S.sceneTargets)||[],current=S&&S.avatarInstanceId;
    pop.innerHTML='<div class="sec"><span>'+esc(T("chooseAvatar"))+'</span></div>'+(targets.length?targets.map(function(t){
      return '<button type="button" class="target-row'+(t.id===current?" on":"")+'" data-id="'+esc(t.id)+'"><span class="nm">'+esc(t.name)+'</span><span class="sub">'+esc(String(t.scene||"").split("/").pop().replace(/\.unity$/i,""))+'</span></button>';
    }).join(""):'<p class="empty-note">'+esc(LT("grid.chooseAvatarHint"))+'</p>');
    var r=this.getBoundingClientRect();pop.style.top=Math.round(r.bottom+6)+"px";if(innerWidth>760)pop.style.left=Math.round(r.left)+"px";
    pop.hidden=false;this.setAttribute("aria-expanded","true");
    var anchor=this;closeOnOutside(pop,anchor,function(){anchor.setAttribute("aria-expanded","false");});
    pop.onclick=function(event){var b=event.target.closest("[data-id]");if(!b)return;pop.hidden=true;anchor.setAttribute("aria-expanded","false");selectTarget(b.dataset.id);};
  };
  function selectTarget(id){
    retrying(function(){return api("/api/target?id="+encodeURIComponent(id));}).then(function(r){if(!r||!r.ok)throw new Error(r&&r.message||T("loadError"));return refreshState();})
      .catch(function(error){toast(error.message,"err");});
  }
  // For the few direct calls left: a busy or reloading Unity is retried quietly for a while.
  function retrying(call,attempt){
    attempt=attempt||0;
    return call().catch(function(error){
      if(!transientError(error)||attempt>=6)throw error;
      return new Promise(function(r){setTimeout(r,400*Math.pow(2,attempt));}).then(function(){return retrying(call,attempt+1);});
    });
  }

  /* ---------- Catalog ---------- */
  var cat={filter:"compatible",show:"",search:"",shop:"",category:"",tag:"",sort:stored("wardrobeSort","added"),hideEmpty:stored("wardrobeHideEmpty","0")==="1",
    page:0,pageCount:1,total:0,items:[],token:0,inflight:false,controller:null,initial:true,error:false};
  if(["added","used","name"].indexOf(cat.sort)<0)cat.sort="added";
  var grid=$("grid"),gridScroll=$("gridScroll"),cardCache=new Map(),selectedFamily="";
  function filterValue(){return cat.show||cat.filter;}
  function query(page){
    return "/api/families?target="+encodeURIComponent(effectiveScope())+"&filter="+filterValue()+"&page="+page+"&pageSize=60&search="+encodeURIComponent(cat.search)+
      "&shop="+encodeURIComponent(cat.shop)+"&category="+encodeURIComponent(cat.category)+"&tag="+encodeURIComponent(cat.tag)+"&hideEmpty="+(cat.hideEmpty?1:0)+
      "&sort="+cat.sort+(cat.sort==="used"?"&used="+encodeURIComponent(JSON.stringify({ids:recentItems()})):"");
  }
  function resetCatalog(){cat.token++;if(cat.controller)cat.controller.abort();cat.items=[];cat.page=0;cat.pageCount=1;cat.total=0;cat.inflight=false;renderGrid();}
  async function loadCatalog(append,preserve){
    if(append&&(cat.inflight||cat.page>=cat.pageCount-1))return;
    if(!S||!S.avatarInstanceId){cat.initial=false;renderGrid();return;}
    if(cat.controller)cat.controller.abort();
    var controller=new AbortController(),token=++cat.token,target=append?cat.page+1:0,last=!append&&preserve?cat.page:target;
    cat.controller=controller;cat.inflight=true;cat.error=false;paintEmpty();
    try{
      var rows=[],result;
      for(var p=target;p<=last;p++){
        result=await api(query(p),{signal:controller.signal,method:"GET",timeout:40000});
        if(token!==cat.token)return;
        if(!result||!Array.isArray(result.items))throw new Error(result&&result.message||T("loadError"));
        rows=rows.concat(result.items);last=Math.min(last,Math.max(0,result.pageCount-1));
      }
      var merged=append?cat.items.concat(rows):rows;
      cat.items=Array.from(new Map(merged.map(function(f){return [f.id,f];})).values());
      cat.page=result.page;cat.pageCount=Math.max(1,result.pageCount);cat.total=result.total;
      var top=gridScroll.scrollTop;renderGrid();
      if(preserve)gridScroll.scrollTop=top;else if(!append)gridScroll.scrollTop=0;
      if(!document.hidden)pingActive(true);
    }catch(error){
      if(token!==cat.token||error.name==="AbortError")return;
      // A busy Unity is shown in the status; the next poll loads the catalog.
      cat.error=true;if(cat.items.length&&!transientError(error))toast(error.message||T("loadError"),"err");
    }finally{
      if(token===cat.token){cat.inflight=false;cat.initial=false;paintEmpty();R.text($("catalogCount"),cat.total?cat.total.toLocaleString():"");setTimeout(maybeMore,50);}
    }
  }
  function renderGrid(){
    var root=gridScroll,cur=effectiveScope();
    R.reconcile(grid,cat.items,function(f){return f.id;},function(f){
      var card=cardCache.get(f.id);
      if(!card){
        card=document.createElement("div");card.className="card";card.tabIndex=0;card.setAttribute("role","button");
        // The preview pipeline owns .well's children; marks and count sit beside it in .frame.
        card.innerHTML='<span class="frame"><span class="well"></span><span class="marks"></span><span class="vc" hidden></span></span><span class="nmrow"><span class="nm"></span><button type="button" class="btn icon-btn sm add">'+icon("i-plus")+'</button></span><span class="cr"></span>';
        card.draggable=true;
        card.ondragstart=function(event){
          if(!connected){event.preventDefault();return;}
          dragItem=card._f;event.dataTransfer.effectAllowed="copy";event.dataTransfer.setData("text/plain",card._f.name);
          var pic=card.querySelector(".well img");if(pic)event.dataTransfer.setDragImage(pic,40,40);
          setTimeout(function(){document.body.classList.add("dragging-item");},0);
        };
        card.querySelector(".add").onclick=function(event){event.stopPropagation();wearRow(card._f,effectiveScope());};
        card.oncontextmenu=function(event){
          var f=card._f;event.preventDefault();
          showMenu(card.querySelector(".add"),(multi?[{label:T("wearIn",lookName(effectiveScope())),act:function(){wearRow(f,effectiveScope());}},{label:T("wearNew"),act:function(){wearRowNew(f);}}]:[{label:T("wear"),act:function(){wearRow(f,"common");}}]).concat(["hr",{label:T("details"),act:function(){openItem(f.id);}}]));
        };
        card.onclick=function(event){if(event.target.closest(".preview-retry"))return;openItem(card._f.id);};
        card.onkeydown=function(event){if(event.target===card&&(event.key==="Enter"||event.key===" ")){event.preventDefault();openItem(card._f.id);}};
        cardCache.set(f.id,card);
      }
      return card;
    },function(card,f){
      card._f=f;
      card.hidden=filterValue()!=="all"&&cat.hideEmpty&&previews.isUnavailable(f.thumb);
      card.classList.toggle("sel",selectedFamily===f.id);
      R.text(card.querySelector(".nm"),f.name);
      var incompatible=Number(f.compat)>1&&!f.compatibleOverride,cr=card.querySelector(".cr");
      R.text(cr,incompatible?f.compatText:[f.shop,f.product].filter(Boolean).join(" · ")||" ");cr.classList.toggle("warn-t",incompatible);
      var vc=card.querySelector(".vc");vc.hidden=!(f.variants>1);R.text(vc,f.variants>1?String(f.variants):"");
      var looks=wornLooks(f),marks=looks.slice(0,3).map(chip).join("")+(looks.length>3?'<i class="more">+'+(looks.length-3)+'</i>':"");
      card.classList.toggle("cur",looks.indexOf(cur)>=0);
      var add=card.querySelector(".add"),addText=multi?T("wearIn",lookName(cur)):T("wear");add.title=addText;add.setAttribute("aria-label",addText+": "+f.name);
      card.classList.toggle("pending",pendingFamilies.has(f.id));
      card.title=f.name+(looks.length?" · "+looks.map(lookName).join(", "):"");
      if(card._marks!==marks){card._marks=marks;card.querySelector(".marks").innerHTML=marks;}
      card.setAttribute("aria-label",f.name+(f.variants>1?", "+f.variants:""));
      previews.observe(card.querySelector(".well"),f.thumb,{priority:1,root:root});
    });
    if(cardCache.size>240)cardCache.forEach(function(card,id){if(cardCache.size>240&&!card.isConnected)cardCache.delete(id);});
    previews.sweep();paintEmpty();
  }
  function paintEmpty(){
    var node=$("gridEmpty"),s=S||{},empty=!cat.items.length,mode="";
    if(!empty){node.hidden=true;return;}
    var filtered=!!(cat.search||cat.shop||cat.category||cat.tag||cat.show||cat.hideEmpty);
    if(!connected&&S)mode="offline";
    else if(!S||cat.initial||cat.inflight||s.indexing)mode="loading";
    else if(!s.avatarInstanceId)mode="target";
    else if(cat.error)mode="error";
    else if(filtered||cat.filter!=="all")mode=filtered?"filters":"none";
    else mode="none";
    var html="";
    if(mode==="loading")html=spinner()+'<span>'+esc(s.indexing&&s.total?T("indexing",s.done||0,s.total):T("loading"))+'</span>';
    else if(mode==="target"){
      var targets=s.sceneTargets||[];
      html='<svg class="icon" aria-hidden="true"><use href="#icon-wardrobe"/></svg><strong>'+esc(T("chooseAvatar"))+'</strong><div class="targets">'+targets.map(function(t){
        return '<button type="button" class="target-row" data-target="'+esc(t.id)+'"><span class="nm">'+esc(t.name)+'</span><span class="sub">'+esc(String(t.scene||"").split("/").pop().replace(/\.unity$/i,""))+'</span><span class="btn sm">'+esc(LT("grid.chooseAvatar"))+'</span></button>';
      }).join("")+'</div>';
    }
    else if(mode==="offline")html='<strong>'+esc(T("offline"))+'</strong><button type="button" class="btn" data-act="retry">'+esc(T("retry"))+'</button>';
    else if(mode==="error")html='<strong>'+esc(T("loadError"))+'</strong><button type="button" class="btn" data-act="retry">'+esc(T("retry"))+'</button>';
    else if(mode==="filters")html='<strong>'+esc(T("noMatch"))+'</strong><button type="button" class="btn" data-act="clear">'+esc(T("clearFilters"))+'</button>';
    else if(cat.filter==="compatible")html='<strong>'+esc(T("noMatch"))+'</strong><button type="button" class="btn" data-act="all">'+esc(T("all"))+'</button>';
    else html='<svg class="icon" aria-hidden="true"><use href="#icon-wardrobe"/></svg><strong>'+esc(T("noItems"))+'</strong>';
    if(node._html!==html){node._html=html;node.innerHTML=html;}
    node.hidden=false;
  }
  $("gridEmpty").onclick=function(event){
    var target=event.target.closest("[data-target]");if(target){selectTarget(target.dataset.target);return;}
    var act=(event.target.closest("[data-act]")||{}).dataset;act=act&&act.act;
    if(act==="retry"){refreshState();loadCatalog();}
    else if(act==="clear")resetFilters();
    else if(act==="all")setFilter("all");
  };
  function maybeMore(){
    if(currentView!=="wardrobe"||cat.inflight||cat.page>=cat.pageCount-1)return;
    var edge=Math.min(innerHeight,gridScroll.getBoundingClientRect().bottom);
    if($("sentinel").getBoundingClientRect().top-edge<600)loadCatalog(true);
  }
  new IntersectionObserver(function(entries){if(entries.some(function(e){return e.isIntersecting;}))maybeMore();},{rootMargin:"600px"}).observe($("sentinel"));
  window.addEventListener("scroll",function(){if(gridScroll.scrollHeight<=gridScroll.clientHeight+1)maybeMore();},{passive:true});
  var scrollFrame=0,demandTimer=0,lastDemand="";
  gridScroll.addEventListener("scroll",function(){
    if(scrollFrame)return;
    scrollFrame=requestAnimationFrame(function(){scrollFrame=0;maybeMore();clearTimeout(demandTimer);demandTimer=setTimeout(function(){var d=previewDemand();if(d&&d.guids+"|"+d.visible!==lastDemand)pingActive(true);},180);});
  },{passive:true});
  function previewDemand(){
    if(currentView!=="wardrobe"||document.hidden)return null;
    var bounds=gridScroll.getBoundingClientRect(),cards=Array.from(grid.children).filter(function(c){return c._f&&!c.hidden;}),visible=[],last=-1;
    cards.forEach(function(card,i){var r=card.getBoundingClientRect();if(r.width&&r.bottom>bounds.top&&r.top<bounds.bottom){visible.push(card);last=i;}});
    var set=new Set(visible.map(function(c){return c._f.thumb;}).filter(Boolean));
    var variants=visible.map(function(c){return c._f.variantGuids||[];}),max=variants.reduce(function(m,v){return Math.max(m,v.length);},0);
    for(var i=0;i<max&&set.size<120;i++)variants.forEach(function(v){if(v[i]&&set.size<120)set.add(v[i]);});
    var vis=Array.from(set).slice(0,120).join(",");
    cards.slice(last+1,last+41).forEach(function(c){if(c._f.thumb&&set.size<120)set.add(c._f.thumb);});
    var d={visible:vis,guids:Array.from(set).slice(0,120).join(",")};lastDemand=d.guids+"|"+d.visible;return d;
  }

  // Toolbar
  var searchTimer=0;
  $("search").addEventListener("input",function(event){clearTimeout(searchTimer);if(!event.isComposing)searchTimer=setTimeout(submitSearch,180);});
  $("search").addEventListener("compositionend",function(){clearTimeout(searchTimer);submitSearch();});
  function submitSearch(){var v=$("search").value.trim();if(v===cat.search)return;cat.search=v;loadCatalog();}
  function setFilter(value){
    cat.filter=value;
    document.querySelectorAll("#compatSeg button").forEach(function(b){var on=b.dataset.f===value;b.classList.toggle("on",on);b.setAttribute("aria-pressed",String(on));});
    loadCatalog();
  }
  $("compatSeg").onclick=function(event){var b=event.target.closest("[data-f]");if(!b)return;if(cat.show){cat.show="";$("showSel").value="";paintFilterCount();}setFilter(b.dataset.f);};
  $("typeTabs").onclick=function(event){
    var b=event.target.closest("[data-cat]");if(!b)return;cat.category=b.dataset.cat;
    document.querySelectorAll("#typeTabs .tab").forEach(function(t){var on=t===b;t.classList.toggle("on",on);t.setAttribute("aria-selected",String(on));});
    loadCatalog();
  };
  $("filterBtn").onclick=function(){
    var pop=$("filterPop"),btn=this;pop.hidden=!pop.hidden;btn.setAttribute("aria-expanded",String(!pop.hidden));
    if(!pop.hidden)closeOnOutside(pop,btn,function(){btn.setAttribute("aria-expanded","false");});
  };
  $("showSel").onchange=function(){cat.show=this.value;$("compatSeg").classList.toggle("dim",!!cat.show);paintFilterCount();loadCatalog();};
  $("shopSel").onchange=function(){cat.shop=this.value;paintFilterCount();loadCatalog();};
  $("tagSel").onchange=function(){cat.tag=this.value;paintFilterCount();loadCatalog();};
  $("sortSel").value=cat.sort;$("sortSel").onchange=function(){cat.sort=this.value;R.store("wardrobeSort",cat.sort);loadCatalog();};
  $("hideEmptySw").checked=cat.hideEmpty;$("hideEmptySw").onchange=function(){cat.hideEmpty=this.checked;R.store("wardrobeHideEmpty",cat.hideEmpty?"1":"0");paintFilterCount();loadCatalog();};
  $("editTags").onclick=function(){$("filterPop").hidden=true;window.WardrobeOrganize.openManager();};
  $("resetFilters").onclick=resetFilters;
  function resetFilters(){
    cat.show=cat.shop=cat.tag=cat.search="";cat.hideEmpty=false;R.store("wardrobeHideEmpty","0");
    $("showSel").value=$("shopSel").value=$("tagSel").value=$("search").value="";$("hideEmptySw").checked=false;$("compatSeg").classList.remove("dim");
    paintFilterCount();loadCatalog();
  }
  function paintFilterCount(){var n=[cat.show,cat.shop,cat.tag,cat.hideEmpty].filter(Boolean).length;$("filterCount").hidden=!n;R.text($("filterCount"),n||"");}
  async function loadShops(){
    try{
      var d=await api("/api/shops",{method:"GET"});if(!d||!d.items)return;
      R.reconcile($("shopSel"),[{name:"",count:0}].concat(d.items),function(x){return x.name;},function(){return document.createElement("option");},function(o,x){o.value=x.name;R.text(o,x.name?x.name+" ("+x.count+")":T("allCreators"));});
      $("shopSel").value=cat.shop;if($("shopSel").value!==cat.shop){cat.shop="";$("shopSel").value="";}
    }catch(_){}
    window.WardrobeOrganize.refresh();
  }
  window.WardrobeOrganize.configure({toast:toast,changed:function(scene,patch){
    if(patch&&patch.familyId&&!cat.tag&&!cat.search){var f=cat.items.find(function(x){return x.id===patch.familyId;});if(f)f.tags=patch.tags;return;}
    if(patch&&patch.sceneOnly){refreshState();loadInstalled();return;}
    detailCache.clear();loadCatalog(false,true);if(scene){refreshState();loadInstalled();}
  }});
  window.WardrobeOrganize.onChange(function(){
    var value=window.WardrobeOrganize.fillTagSelect($("tagSel"),cat.tag);
    if(value!==cat.tag){cat.tag=value;paintFilterCount();loadCatalog();}
  });

  /* ---------- Wearing panel ---------- */
  function paintWearing(){
    var s=S||{},id=effectiveScope(),items=scopedItems(id);
    paintHead();
    var list=$("wearList");
    R.reconcile(list,items,function(it){return it.guid+"|"+it.instanceId+"|"+(it.path||"");},function(){
      var b=document.createElement("button");b.type="button";b.className="worn";
      b.innerHTML='<span class="thumb-s"></span><span class="worn-copy"><span class="t"></span><span class="s"></span></span>';
      b.onclick=function(){openItem(b._it.familyId,b._it.guid,b._it);};return b;
    },function(b,it){
      b._it=it;var variant=it.variant&&it.variant.toLowerCase()!=="default"?it.variant:LT("variant.default");
      R.text(b.querySelector(".t"),it.family);var sub=b.querySelector(".s");
      // Queued changes show here at once, in the state they are in.
      b.classList.toggle("queued",!!it.queued);b.classList.toggle("removing",!!it.removing);
      var q=it.queued?T("qWear"):it.removing?T("qRemove"):"";
      R.text(sub,q||(it.setupWarning?it.setupWarning:variant));sub.classList.toggle("warn-t",!q&&!!it.setupWarning);
      b.title=it.family+" · "+variant;b.classList.toggle("hl",!!(item&&item.instance&&item.instance.instanceId===it.instanceId));
      previews.observe(b.querySelector(".thumb-s"),it.guid,{priority:2,root:$("wearBody")});
    });
    var empty=list.querySelector(".empty-note");
    if(!items.length&&!empty){empty=document.createElement("p");empty.className="empty-note";list.appendChild(empty);}
    if(empty){if(items.length)empty.remove();else R.text(empty,s.avatarInstanceId?T("nothingWorn"):T("chooseAvatar"));}
    var btn=$("uploadBtn");btn.disabled=!connected||!s.avatarInstanceId;
    R.text(btn,upload.running?T("uploadingN",Math.min((upload.q.index||0)+1,upload.q.total||1),upload.q.total||1):
      multi&&id!=="common"?T("uploadLook"):T("upload"));
    paintNotices();paintPhotoBlock($("lookPhoto"),multi?id:"common");
  }
  $("uploadBtn").onclick=function(){
    if(!multi){openSceneUpload();return;}
    if(upload.running){openUpload(null);return;}
    // The look on screen; Shared items uploads every included look. Several looks: the Looks page.
    var id=effectiveScope();
    openUpload(id==="common"?null:[id]);
  };
  // Changes Unity refused stay on the look they were for, with Retry, until dismissed.
  function paintNotices(){
    var node=$("notices");if(!node)return;
    var id=effectiveScope(),records=outboxFailed().filter(function(e){return (e.effect?(multi?e.effect.target:"common"):e.scope||id)===id;});
    R.reconcile(node,records,function(r){return String(r.id);},function(){
      var d=document.createElement("div");d.className="notice attn";
      d.innerHTML='<span class="ic">'+icon("i-warn","warn-t")+'</span><span class="ev-copy"><strong></strong><span class="sub"></span><span class="acts"><button type="button" class="btn sm" data-a="retry"></button><button type="button" class="btn btn-ghost sm" data-a="dismiss"></button></span></span>';
      d.onclick=function(event){
        var a=(event.target.closest("[data-a]")||{}).dataset;a=a&&a.a;if(!a)return;
        if(a==="retry")retryEntry(d._r.id);else dismissEntry(d._r.id);
      };
      return d;
    },function(d,r){
      d._r=r;R.text(d.querySelector("strong"),r.label);R.text(d.querySelector(".sub"),r.error||T("failed"));
      R.text(d.querySelector('[data-a="retry"]'),T("retry"));R.text(d.querySelector('[data-a="dismiss"]'),T("dismiss"));
    });
  }

  /* ---------- Item panel ---------- */
  var item=null;
  function familyUrl(id,target){return "/api/family?id="+encodeURIComponent(id)+"&target="+encodeURIComponent(target);}
  function openItem(id,selGuid,instance){
    markItemUsed(id);selectedFamily=id;
    grid.querySelectorAll(".card.sel").forEach(function(c){c.classList.remove("sel");});var card=cardCache.get(id);if(card)card.classList.add("sel");
    var panel=$("itemDlg"),token={};
    item={id:id,token:token,instance:instance||null,selGuid:selGuid||""};
    if(currentView!=="wardrobe")setView("wardrobe");
    if(!panel.open)panel.showModal();
    paintWearing();
    var cached=detailCache.get(id+"|"+effectiveScope());
    if(cached){renderItem(cached);return;}
    var row=cat.items.find(function(f){return f.id===id;}),guess=row?{name:row.name,shop:[row.shop,row.product].filter(Boolean).join(" · "),guid:selGuid||row.thumb}:
      instance?{name:instance.family,shop:"",guid:instance.guid}:null;
    panel.innerHTML=itemHead()+(guess?'<div class="item-grid"><div class="item-media"><div class="big" id="itBig"></div></div><div class="item-body"><h2 class="item-title" id="itTitle">'+esc(guess.name)+'</h2><div class="item-meta">'+(guess.shop?'<span>'+esc(guess.shop)+'</span>':'')+'</div><div class="loading slim">'+spinner()+'</div></div></div>':
      '<div class="loading">'+spinner()+'<span>'+esc(T("loading"))+'</span></div>');wireItemHead();
    if(guess&&guess.guid)previews.bind($("itBig"),guess.guid,{priority:0,detail:true});
    // Unity busy (applying a change, importing): open from the catalog row, fill in details when they arrive.
    var early=row?setTimeout(function(){if(item&&item.token===token&&!item.d)renderItem(rowFamily(row));},250):0;
    api(familyUrl(id,effectiveScope()),{method:"GET"}).then(function(d){
      if(!item||item.token!==token)return;
      if(!d||!d.variants)throw new Error(d&&d.message||LT("err.notfound"));
      clearTimeout(early);
      detailCache.set(id+"|"+effectiveScope(),d);if(detailCache.size>96)detailCache.delete(detailCache.keys().next().value);
      if(item.d&&item.d.fromRow)adoptFamily(d);else renderItem(d);
    }).catch(function(error){
      clearTimeout(early);
      if(!item||item.token!==token||(item.d&&item.d.fromRow))return;
      panel.innerHTML=itemHead()+'<div class="loading"><span>'+esc(error.message||T("loadError"))+'</span><button type="button" class="btn sm" id="itRetry">'+esc(T("retry"))+'</button></div>';wireItemHead();
      $("itRetry").onclick=function(){openItem(id,selGuid,instance);};
    });
  }
  // What the catalog row already knows about an item: enough for the panel and Wear.
  function rowFamily(row){
    var guids=Array.isArray(row.variantGuids)&&row.variantGuids.length?row.variantGuids:[row.thumb];
    return {id:row.id,name:row.name,shop:row.shop,product:row.product,tags:row.tags||[],hidden:row.hidden||0,fromRow:true,
      variants:guids.map(function(g){return {guid:g,variant:"",colorway:"",shop:row.shop,product:row.product,compat:row.compat,compatText:row.compatText,compatibleOverride:!!row.compatibleOverride};})};
  }
  // Unity's details for a panel opened from the catalog row: patch in place when the variants match.
  function adoptFamily(d){
    var it=item;if(!it)return;
    var variants=itemVariants(d,it),same=variants.length===it.variants.length&&variants.every(function(x,n){return x.guid===it.variants[n].guid;});
    if(!same){it.keepGuid=it.v&&it.v.guid;renderItem(d);return;}
    it.d=d;it.variants=variants;it.v=variants[it.i];
    var strip=$("itStrip");
    if(strip)Array.from(strip.children).forEach(function(b,n){b.title=variantLabel(variants,variants[n],n);b.setAttribute("aria-label",b.title);});
    window.WardrobeOrganize.renderDetail($("itTags"),d);
    window.WardrobeOrganize.renderHide($("itHide"),d);
    selectVariant(it.i,true);
  }
  function itemVariants(d,it){
    var variants=!it.selGuid&&filterValue()==="compatible"?d.variants.filter(function(x){return x.compat===0||x.compat===1;}):d.variants;
    return variants.length?variants:d.variants;
  }
  function itemHead(){
    return '<button type="button" class="btn btn-ghost icon-btn sm item-x" id="itClose" aria-label="'+esc(T("close"))+'">'+icon("i-x")+'</button>';
  }
  function wireItemHead(){$("itClose").onclick=function(){closeItem();};}
  $("itemDlg").addEventListener("cancel",function(event){event.preventDefault();closeItem();});
  $("itemDlg").addEventListener("click",function(event){if(event.target===this)closeItem();});
  function closeItem(force){
    if(!force&&item&&item.dirty&&!confirm(T("discardChanges")))return;
    item=null;selectedFamily="";grid.querySelectorAll(".card.sel").forEach(function(c){c.classList.remove("sel");});
    var dlg=$("itemDlg");if(dlg.open)dlg.close();dlg.innerHTML="";paintWearing();
  }
  function variantLabel(variants,x,n){
    var label=String(x.variant||"").trim();
    if(label&&label.toLowerCase()!=="default"&&variants.filter(function(v){return v.variant===label;}).length===1)return label;
    var color=String(x.colorway||"").trim();
    if(color&&variants.filter(function(v){return v.colorway===color;}).length===1)return color;
    if(variants.length===1)return LT("variant.default");
    var base=String(x.source||"").split("/").pop().replace(/\.prefab$/i,"");
    return base&&variants.filter(function(v){return String(v.source||"").split("/").pop().replace(/\.prefab$/i,"")===base;}).length===1?base:LT("detail.variant",n+1);
  }
  function compatClass(c){return c===0?"ok-t":c===1?"warn-t":"bad-t";}
  function renderItem(d){
    var it=item;if(!it)return;
    var variants=itemVariants(d,it);
    var index=0,keep=it.selGuid||it.keepGuid;
    if(keep)variants.forEach(function(x,n){if(x.guid===keep)index=n;});
    else{var look=multi?effectiveScope():"common",worn=variants.findIndex(function(x){return (wornIndex.get(x.guid)||new Set()).has(look);});if(worn>=0)index=worn;}
    // A re-render (details replacing the catalog-row panel) keeps the Look the user picked.
    it.d=d;it.variants=variants;it.dest=it.dest||(it.instance?(it.instance.target||"common"):effectiveScope());
    var panel=$("itemDlg"),multiVariant=variants.length>1,oldBig=$("itBig");
    panel.innerHTML=itemHead()+'<div class="item-grid"><div class="item-media">'+
      '<div class="big" id="itBig"></div>'+
      '<div class="vlabel"><span id="itVname"></span><span class="sub" id="itVcount"></span></div>'+
      (multiVariant?'<div class="vstrip" id="itStrip"></div>':'')+
      '</div><div class="item-body" id="itBody">'+
      '<h2 class="item-title" id="itTitle">'+esc(d.name)+'</h2><div class="item-meta" id="itMeta"></div>'+
      '<div class="wear-row" id="itActs"></div>'+
      '<div class="rows">'+
        (multi?'<div class="row"><span class="lbl">'+esc(T("look"))+'</span><div class="ctl"><select id="itLook" aria-label="'+esc(T("look"))+'"></select></div></div>':'')+
        '<div class="row"><span class="lbl">'+esc(T("menuGroup"))+'</span><div class="ctl"><select id="itGroup" aria-label="'+esc(T("menuGroup"))+'" disabled><option value="">'+esc(T("none"))+'</option></select><button type="button" class="btn btn-ghost icon-btn sm" id="itNewGroup" title="'+esc(T("newGroup"))+'" aria-label="'+esc(T("newGroup"))+'">'+icon("i-plus")+'</button></div></div>'+
        '<label class="row"><span class="lbl">'+esc(T("partToggles"))+'</span><input type="checkbox" class="sw" id="itToggles" disabled></label>'+
        '<label class="row" id="itSyncRow"><span class="lbl">'+esc(T("blendshapeSync"))+'</span><input type="checkbox" class="sw" id="itSync"></label>'+
        '<div class="row col" id="itTags"></div>'+
        '<details class="more"><summary><span>'+esc(T("more"))+'</span>'+icon("i-down")+'</summary><div class="more-body">'+
          '<label class="row"><span class="lbl">'+esc(T("markCompatible"))+'</span><input type="checkbox" class="sw" id="itCompat"></label>'+
          '<div id="itHide" class="detail-hide"></div>'+
          '<div class="acts">'+(S&&S.ai?'<button type="button" class="btn sm" id="itAi">'+esc(T("aiName"))+'</button>':'')+'<button type="button" class="btn btn-ghost sm" id="itReport">'+esc(T("report"))+'</button></div>'+
          '<dl class="tech" id="itTech"></dl>'+
        '</div></details>'+
      '</div>'+
      '<div class="settle" id="itSettle" hidden><span class="sub" id="itSettleMsg"></span><button type="button" class="btn btn-ghost sm" id="itCancel">'+esc(T("cancel"))+'</button><button type="button" class="btn btn-primary sm" id="itApply">'+esc(T("apply"))+'</button></div>'+
    '</div></div>';
    wireItemHead();
    // The placeholder's picture stays on screen; bind swaps it only once the variant's image has decoded.
    if(oldBig&&oldBig.querySelector("img"))$("itBig").replaceWith(oldBig);
    // Until Unity answers, show the controls the worn list predicts, so nothing jumps when it does.
    $("itSyncRow").hidden=wornHere(variants[index].guid,it.dest);
    if(multi){
      var sel=$("itLook");
      [{id:"common",name:T("sharedItems")}].concat(presets()).forEach(function(p){sel.add(new Option(p.name,p.id));});
      sel.value=it.dest;sel.onchange=function(){it.dest=sel.value;loadMemberships();};
    }
    if(multiVariant){
      var strip=$("itStrip");
      variants.forEach(function(x,n){
        var b=document.createElement("span");b.className="vthumb";b.tabIndex=0;b.setAttribute("role","button");b.title=variantLabel(variants,x,n);b.setAttribute("aria-label",b.title);
        b.innerHTML='<span class="vimg"></span>';b.onclick=function(){if(n!==it.i)selectVariant(n);};b.onkeydown=function(e){if(e.key==="Enter"||e.key===" "){e.preventDefault();b.click();}};strip.appendChild(b);
        previews.observe(b.querySelector(".vimg"),x.guid,{priority:1,root:strip});
      });
      strip.addEventListener("wheel",function(e){if(Math.abs(e.deltaY)<=Math.abs(e.deltaX))return;var max=strip.scrollWidth-strip.clientWidth;if(max<=0)return;e.preventDefault();strip.scrollLeft+=e.deltaY;},{passive:false});
    }
    window.WardrobeOrganize.renderDetail($("itTags"),d);
    window.WardrobeOrganize.renderHide($("itHide"),d);
    $("itReport").onclick=function(){window.WardrobeReporting.openItem(it.d,it.v);};
    if($("itAi"))$("itAi").onclick=function(){aiName(this,it.d);};
    $("itSync").checked=stored("wardrobeFollowBody","1")!=="0";
    $("itSync").onchange=function(){R.store("wardrobeFollowBody",this.checked?"1":"0");};
    $("itNewGroup").onclick=newGroup;
    $("itCancel").onclick=function(){paintSettings(true);};
    $("itApply").onclick=applySettings;
    $("itToggles").onchange=function(){if(!it.memb)R.store("wardrobeGeneratePartToggles",this.checked?"1":"0");paintDirty();};
    $("itGroup").onchange=paintDirty;
    selectVariant(index);
  }
  // keepStatus: same variant with fresh details; its worn status and settings stay.
  function selectVariant(n,keepStatus){
    var it=item;if(!it)return;
    it.i=n;it.v=it.variants[n];if(!keepStatus)it.afterReady=null;
    var v=it.v,d=it.d;
    if(it.instance&&it.instance.guid!==v.guid)it.instance=null;
    R.text($("itVname"),variantLabel(it.variants,v,n));
    R.text($("itVcount"),it.variants.length>1?(n+1)+" / "+it.variants.length:"");
    var strip=$("itStrip");
    paintStripMarks();
    if(strip)Array.from(strip.children).forEach(function(b,k){
      b.classList.toggle("on",k===n);b.setAttribute("aria-pressed",String(k===n));
      if(k===n&&(b.offsetLeft<strip.scrollLeft||b.offsetLeft+b.offsetWidth>strip.scrollLeft+strip.clientWidth))strip.scrollLeft=Math.max(0,b.offsetLeft-strip.clientWidth/2);
    });
    var shop=[v.shop||d.shop,v.product].filter(Boolean).join(" · ");
    $("itMeta").innerHTML=(shop?'<span>'+esc(shop)+'</span><span>·</span>':'')+'<span class="'+compatClass(v.compat)+'">'+(v.compat===0&&!/^\s*✓/.test(v.compatText||"")?"✓ ":"")+esc(v.compatText||"")+'</span>';
    if(v.explanation)$("itMeta").title=v.explanation;
    previews.bind($("itBig"),v.guid,{priority:0,detail:true,requireHi:true});
    $("itCompat").checked=!!v.compatibleOverride;$("itCompat").onchange=function(){compatOverride(this);};
    var rows=[[T("source"),v.source],[T("setup"),v.setup?T("yes"):T("no")],[T("confidence"),v.confidence||"—"]];
    if(v.mats&&v.mats.length)rows.push([T("mats"),v.mats.join(", ")]);
    if(v.parts&&v.parts.length)rows.push([T("parts"),v.parts.join(", ")]);
    $("itTech").innerHTML=rows.map(function(r){return '<dt>'+esc(r[0])+'</dt><dd>'+esc(r[1]==null?"—":r[1])+'</dd>';}).join("");
    if(!keepStatus)loadMemberships();
  }
  // Which Looks wear this variant, and the menu groups of the destination Look.
  // quiet: refresh after a queued change applied, without flashing the panel back to loading.
  function loadMemberships(quiet){
    var it=item;if(!it)return;
    quiet=quiet===true&&it.ready;
    var token=it.mtoken={},guid=it.v.guid,dest=it.dest;
    // From the cache when it can: the panel is usable at once even while Unity is busy applying
    // something else, and Unity's fresh answer replaces it quietly when it arrives.
    var m=memberCache.get(guid),g=cachedGroups(dest);
    // Not worn in this look: there is nothing about the item to ask Unity for.
    if(!m&&g&&!wornHere(guid,dest))m=[];
    var instant=!!(m&&g);
    if(instant)applyMemberships(it,{presets:m},{ok:1,groups:g});
    else if(!quiet){it.ready=false;it.memb=null;paintActions();$("itGroup").disabled=true;$("itToggles").disabled=true;$("itBody").dataset.loading="1";}
    Promise.all([fetchMembers(guid),fetchGroups(dest)]).then(function(results){
      if(item!==it||it.mtoken!==token||it.v.guid!==guid||it.dest!==dest)return;
      // Never overwrite settings the user is changing.
      if(it.ready&&settingsDirty())return;
      applyMemberships(it,{presets:results[0]},{ok:1,groups:results[1]});
    }).catch(function(error){
      if(item!==it||it.mtoken!==token||instant)return;
      it.ready=false;$("itActs").innerHTML='<span class="sub">'+esc(error.message)+'</span><button type="button" class="btn sm" id="itRetryM">'+esc(T("retry"))+'</button>';
      $("itRetryM").onclick=loadMemberships;
    });
  }
  // Item status (which looks wear a variant, part toggles) by variant guid, and menu groups by look.
  // Applied changes patch these in place (it.memb and it.groups point into them).
  var memberCache=new Map(),groupCache=new Map();
  function forgetMemberships(){memberCache.clear();groupCache.clear();}
  // A queued change Unity has not applied yet: its answer would undo what the page shows.
  function touching(guid,look){
    return outbox.some(function(e){
      if(!ACTIVE[e.state])return false;
      if(guid&&((e.effect&&e.effect.guid===guid)||(e.key&&e.key.indexOf("settings:"+guid+":")===0)))return true;
      return !!look&&(e.scope===look||realLook(e.scope||"")===look);
    });
  }
  function fetchMembers(guid){
    return api("/api/prefab_presets?guid="+encodeURIComponent(guid),{method:"GET"}).then(function(m){
      if(!m||!Array.isArray(m.presets))throw new Error(LT("detail.presetLoadFailed"));
      var have=memberCache.get(guid);
      if(have&&(m.stale||touching(guid,null)))return have;
      memberCache.set(guid,m.presets);return m.presets;
    });
  }
  function cachedGroups(look){return STAND_IN_ONE.test(look)&&!newLooks[look]?[]:groupCache.get(realLook(look))||null;}
  function fetchGroups(look){
    // A look Unity is still creating has no groups yet.
    if(STAND_IN_ONE.test(look)&&!newLooks[look])return Promise.resolve([]);
    var id=realLook(look);
    return api("/api/menu_groups?id="+encodeURIComponent(id),{method:"GET"}).then(function(g){
      if(!g||!g.ok||!Array.isArray(g.groups))throw new Error(g&&g.message||LT("detail.groupsLoadFailed"));
      var have=groupCache.get(id);
      if(have&&(g.stale||touching(null,id)))return have;
      groupCache.set(id,g.groups);return g.groups;
    });
  }
  // After a wear or remove applied: the status changed, so read it again in the background.
  function refreshMemberships(guid,look){
    memberCache.delete(guid);groupCache.delete(realLook(look));
    if(item&&item.v&&item.v.guid===guid)loadMemberships(true);
    else{fetchMembers(guid).catch(function(){});fetchGroups(look).catch(function(){});}
  }
  // The current look's menu groups, ready before the first item is opened.
  function warmGroups(){var look=effectiveScope();if(S&&S.avatarInstanceId&&!cachedGroups(look))fetchGroups(look).catch(function(){});}
  function applyMemberships(it,m,g){
    if(!m||!Array.isArray(m.presets))throw new Error(LT("detail.presetLoadFailed"));
    if(!g||!g.ok||!Array.isArray(g.groups))throw new Error(g&&g.message||LT("detail.groupsLoadFailed"));
    it.memberships=m.presets;it.memb=m.presets.find(function(p){return p.id===it.dest;})||null;it.groups=g.groups;
    var paths=it.memb?it.memb.paths||[]:[],assigned=paths.map(function(path){var grp=it.groups.find(function(x){return (x.paths||[]).indexOf(path)>=0;});return grp?grp.id:"";});
    var mixed=assigned.some(function(x){return x!==assigned[0];});
    it.savedGroup=mixed?"__mixed":assigned[0]||"";
    it.savedToggles=it.memb?!!it.memb.partToggles:stored("wardrobeGeneratePartToggles","0")==="1";
    it.savedMixed=!!(it.memb&&it.memb.partTogglesMixed);
    var sel=$("itGroup");
    sel.innerHTML='<option value="">'+esc(T("none"))+'</option>'+it.groups.map(function(x){return '<option value="'+esc(x.id)+'">'+esc(x.name)+'</option>';}).join("")+(mixed?'<option value="__mixed" disabled>'+esc(LT("detail.mixedGroups"))+'</option>':'');
    it.ready=true;delete $("itBody").dataset.loading;paintSettings(true);
    var after=it.afterReady;it.afterReady=null;if(after)after();
  }
  function paintSettings(reset){
    var it=item;if(!it||!it.ready)return;
    if(reset){$("itGroup").value=it.savedGroup;var t=$("itToggles");t.checked=it.savedToggles;t.indeterminate=it.savedMixed;}
    $("itGroup").disabled=false;$("itToggles").disabled=false;
    $("itSyncRow").hidden=!!it.memb;
    paintActions();paintDirty();
  }
  function settingsDirty(){
    var it=item;if(!it||!it.ready)return false;
    var t=$("itToggles");return $("itGroup").value!==it.savedGroup||t.checked!==it.savedToggles||t.indeterminate!==it.savedMixed;
  }
  function paintDirty(){
    var it=item;if(!it)return;
    var dirty=!!it.memb&&settingsDirty();it.dirty=dirty;
    $("itSettle").hidden=!dirty;R.text($("itSettleMsg"),dirty?T("unsaved"):"");
    var acts=$("itActs");if(acts)acts.querySelectorAll("button").forEach(function(b){b.disabled=dirty&&b.id!=="itCancelQ";});
  }
  function sameLook(x,dest){return (multi?(x.target||"common"):"common")===(multi?dest:"common");}
  function paintActions(){
    var it=item,acts=$("itActs");if(!it||!acts)return;
    var pend=pendingFor(it.v.guid,it.dest);
    var wornNow=installed.some(function(x){return x.guid===it.v.guid&&sameLook(x,it.dest)&&!x.removing&&!x.queued;});
    // Loading: the worn list stands in for Unity's answer, so the buttons are the final ones.
    var memb=it.ready?!!it.memb:wornNow;
    var key=[pend?pend.id+pend.state:"",wornNow,memb,installed.length,it.v.guid].join("|");
    // A queued change for this variant: say so, and let it be cancelled until it is sent.
    if(pend||(wornNow&&!memb)){
      if(acts._key===key)return;acts._key=key;
      var removing=pend&&pend.effect.type==="remove";
      acts.innerHTML='<span class="q-state" role="status">'+spinner()+'<span><strong>'+esc(T(removing?"qRemove":"qWear"))+'</strong><span class="sub">'+esc(pend?entryState(pend):T("stApplying"))+'</span></span></span>'+
        (pend&&pend.state==="waiting"?'<button type="button" class="btn" id="itCancelQ">'+esc(T("cancel"))+'</button>':'');
      if($("itCancelQ"))$("itCancelQ").onclick=function(){cancelEntry(pend.id);};
      return;
    }
    if(acts._key===key&&acts.querySelector("button"))return paintDirty();
    acts._key=key;
    var others=installed.filter(function(x){return x.familyId===it.d.id&&sameLook(x,it.dest)&&x.guid!==it.v.guid&&!x.removing;});
    if(wornNow&&memb){
      acts.innerHTML='<button type="button" class="btn btn-primary" id="itFit">'+esc(T("fit"))+'</button><button type="button" class="btn" id="itRemove">'+esc(T("remove"))+'</button><button type="button" class="btn icon-btn" id="itMore" aria-label="'+esc(T("wearOptions"))+'">'+icon("i-more")+'</button>';
      $("itFit").onclick=whenReady(function(){openFit();});
      $("itRemove").onclick=whenReady(function(){removeFlow(this);});
      $("itMore").onclick=whenReady(function(){showMenu(this,[{label:T("addCopy"),act:function(){wear("copy");}}].concat(multi?[{label:T("wearNew"),act:function(){wear("new");}}]:[]));});
    }else{
      // Another variant is already worn: Wear adds this one next to it (left + right earrings),
      // Replace swaps it out (colorways). Both stay visible; variants are named like the strip.
      var vs=it.d.variants||[];
      var wornName=function(o){var k=vs.findIndex(function(x){return x.guid===o.guid;});return k>=0?variantLabel(vs,vs[k],k):(o.variant||LT("variant.default"));};
      acts.innerHTML='<button type="button" class="btn btn-primary" id="itWear">'+esc(T("wear"))+'</button>'+
        (others.length?'<button type="button" class="btn replace-btn" id="itReplace">'+(others.length>1?'<span>'+esc(T("replace"))+'</span>'+icon("i-down"):'<span>'+esc(T("replaceV",wornName(others[0])))+'</span>')+'</button>':'')+
        (multi?'<button type="button" class="btn" id="itWearNew">'+icon("i-plus")+esc(T("wearNew"))+'</button>':'');
      if($("itWearNew"))$("itWearNew").onclick=function(){wear("new");};
      $("itWear").onclick=function(){wear("wear");};
      if($("itReplace"))$("itReplace").onclick=function(){
        if(others.length===1){wear("replace",others[0]);return;}
        showMenu(this,others.map(function(o){return {label:T("replaceV",wornName(o)+(o.path?" · "+String(o.path).split("/").pop():"")),act:function(){wear("replace",o);}};}));
      };
    }
    paintDirty();
  }
  // A click before Unity has answered runs once it has, if that button is still there.
  function whenReady(fn){
    return function(){
      var it=item,id=this.id;if(!it)return;
      if(it.ready){fn.call(this);return;}
      it.afterReady=function(){var b=$(id);if(b&&!b.disabled)fn.call(b);};
      this.classList.add("armed");
    };
  }
  function wornHere(guid,dest){return installed.some(function(x){return x.guid===guid&&sameLook(x,dest)&&!x.removing&&!x.queued;});}
  // Worn dots on the variant strip follow the worn list, queued changes included.
  function paintStripMarks(){
    var it=item,strip=$("itStrip");if(!it||!strip||!it.variants)return;
    var look=multi?it.dest:"common";
    Array.from(strip.children).forEach(function(b,k){
      var v=it.variants[k];if(!v)return;
      var has=b.querySelector(".ldot"),worn=(wornIndex.get(v.guid)||new Set()).has(look);
      if(worn&&!has)b.insertAdjacentHTML("afterbegin",chip(look));else if(!worn&&has)has.remove();
    });
  }
  // Queued: the item shows as worn at once, and the page moves to the look it went into. Unity shows that look too
  // (it selects the look it dressed), so a new look never sits on top of the previous one.
  function wearItem(o){
    var moves=multi&&o.dest!=="common"&&o.dest!==scope;
    var e=enqueue({label:o.mode==="replace"?T("replaceV",o.name):T("actWear",o.name),refresh:"catalog",shows:moves,
      effect:{type:"wear",guid:o.guid,familyId:o.familyId,family:o.name,variant:o.variant,target:o.dest,replaceGuid:o.replaceGuid||"",replaceId:o.replaceId||""},
      url:"/api/install?guid="+encodeURIComponent(o.guid)+"&allow=0&toggles="+(o.toggles?1:0)+"&switch="+(o.replaceGuid?1:0)+"&copy="+(o.mode==="copy"?1:0)+
        "&replaceId="+encodeURIComponent(o.replaceId||"")+"&replaceGuid="+encodeURIComponent(o.replaceGuid||"")+"&target="+encodeURIComponent(o.dest)+"&group="+encodeURIComponent(o.group||"")+"&sync="+(o.sync?1:0),
      onDone:function(){workflowRevision++;refreshMemberships(o.guid,o.dest);}});
    if(moves)moveScope(o.dest);
    // New items join the end of the Wearing list: bring the queued row into view.
    var row=Array.from($("wearList").children).find(function(b){return b._it&&b._it.qid===e.id;});
    if(row&&!matchMedia("(max-width:760px)").matches)row.scrollIntoView({block:"nearest"});
    return e;
  }
  // Straight from a catalog card, with the variant its picture shows and the saved choices.
  function rowSpec(f,dest){return {guid:f.thumb,familyId:f.id,name:f.name,variant:"",dest:dest,mode:"wear",toggles:stored("wardrobeGeneratePartToggles","0")==="1",sync:stored("wardrobeFollowBody","1")!=="0"};}
  function wearRow(f,dest){
    if(installed.some(function(x){return x.guid===f.thumb&&sameLook(x,dest)&&!x.removing;})){if(multi)selectLook(dest);return;}
    markItemUsed(f.id);var e=wearItem(rowSpec(f,dest));
    toast(T("addedTo",f.name,multi?lookName(dest):LT("ui.avatar")),"",{label:T("undo"),act:function(){
      if(e.state==="waiting"){cancelEntry(e.id);return;}
      var target=e.effect.target;
      enqueue({label:T("actRemove",f.name),refresh:"catalog",effect:{type:"remove",guid:f.thumb,familyId:f.id,target:target,instanceId:""},
        url:"/api/preset_remove_item?guid="+encodeURIComponent(f.thumb)+"&target="+encodeURIComponent(target)+"&item=&instanceId=&latest=1",onDone:function(){refreshMemberships(f.thumb,target);}});
    }});
  }
  function wearRowNew(f){markItemUsed(f.id);wearNewLook(f.name,function(dest){return rowSpec(f,dest);});}
  // One step: a look named after the item, wearing it, on screen in Unity, with its name ready to type over.
  function wearNewLook(name,spec){
    var e=createLook(uniqueLookName(name),true),dest=e.look.id;
    wearItem(spec(dest));closeItem(true);
    if(currentView!=="wardrobe")setView("wardrobe");
    startRename(dest);
  }
  function wear(mode,replaced){
    // Needs nothing from Unity's answer: before it arrives the defaults apply (no menu group, saved part-toggle choice).
    var it=item;if(!it||!it.v)return;
    var v=it.v,d=it.d,dest=it.dest,group=it.ready&&$("itGroup").value!=="__mixed"?$("itGroup").value:"";
    var toggles=it.ready?$("itToggles").checked:stored("wardrobeGeneratePartToggles","0")==="1",sync=stored("wardrobeFollowBody","1")!=="0";
    R.store("wardrobeGeneratePartToggles",toggles?"1":"0");markItemUsed(d.id);
    var name=variantLabel(it.variants,v,it.i),replaceId=replaced&&!String(replaced.instanceId).startsWith("q")?String(replaced.instanceId):"";
    var replaceGuid=mode==="replace"&&replaced?replaced.guid:"";
    var spec={guid:v.guid,familyId:d.id,name:d.name,variant:name,dest:dest,mode:mode,group:mode==="new"?"":group,toggles:toggles,sync:sync,replaceGuid:replaceGuid,replaceId:replaceId};
    if(mode==="new"){wearNewLook(d.name,function(look){return Object.assign(spec,{dest:look});});return;}
    wearItem(spec);
  }
  function removeFlow(anchor){
    var it=item;if(!it||!it.memb)return;
    var ids=it.memb.instanceIds||[],paths=it.memb.paths||[];
    var copies=paths.length===ids.length?paths.map(function(p,i){return {path:p,id:Number(ids[i])};}).filter(function(c){return c.id;}):[];
    function run(copy){
      if(!confirm(T("removeConfirm",it.d.name,multi?lookName(it.dest):LT("ui.avatar"))))return;
      doRemove(copy);
    }
    var preferred=it.instance&&copies.find(function(c){return c.id===it.instance.instanceId;});
    if(copies.length<=1||preferred)run(preferred||copies[0]||null);
    else showMenu(anchor,copies.map(function(c,i){return {label:T("copyLabel",T("copyN",i+1),String(c.path).split("/").pop()),act:function(){run(c);}};}));
  }
  function doRemove(copy){
    var it=item;if(!it)return;var v=it.v,dest=it.dest;
    // "latest" lets Unity pick the copy itself if this one was replaced in the meantime.
    enqueue({label:T("actRemove",it.d.name),refresh:"catalog",
      effect:{type:"remove",guid:v.guid,familyId:it.d.id,target:dest,instanceId:copy?String(copy.id):""},
      url:"/api/preset_remove_item?guid="+encodeURIComponent(v.guid)+"&target="+encodeURIComponent(dest)+"&item="+encodeURIComponent(copy?copy.path:"")+"&instanceId="+encodeURIComponent(copy?copy.id:"")+"&latest=1",
      onDone:function(){refreshMemberships(v.guid,dest);}});
  }
  function applySettings(){
    var it=item;if(!it||!it.memb||!settingsDirty())return;
    var group=$("itGroup").value,t=$("itToggles"),changeGroup=group!==it.savedGroup,changeToggles=t.checked!==it.savedToggles||t.indeterminate!==it.savedMixed;
    var before={group:it.savedGroup,toggles:it.savedToggles,mixed:it.savedMixed};
    // Saved on screen now; Unity catches up in order.
    if(changeGroup){
      it.savedGroup=group;
      // Move this item's paths to the chosen group in the cached groups, so reopening it shows the change.
      var paths=it.memb.paths||[];
      (it.groups||[]).forEach(function(x){x.paths=(x.paths||[]).filter(function(p){return paths.indexOf(p)<0;});if(x.id===group)x.paths=x.paths.concat(paths);});
    }
    if(changeToggles){it.savedToggles=t.checked;it.savedMixed=false;t.indeterminate=false;it.memb.partToggles=t.checked?1:0;it.memb.partTogglesMixed=0;}
    paintSettings(false);
    enqueue({key:"settings:"+it.v.guid+":"+it.dest,label:T("settingsQ",it.d.name),scope:it.dest,
      url:"/api/item_settings?guid="+encodeURIComponent(it.v.guid)+"&target="+encodeURIComponent(it.dest)+(changeGroup?"&group="+encodeURIComponent(group):"")+(changeToggles?"&toggles="+(t.checked?1:0):""),
      onDone:function(){installedSignature="";},
      onFail:function(){memberCache.delete(it.v.guid);groupCache.delete(realLook(it.dest));if(item===it){it.savedGroup=before.group;it.savedToggles=before.toggles;it.savedMixed=before.mixed;paintSettings(true);}}});
  }
  function newGroup(){
    var it=item;if(!it||!it.ready)return;
    var name=prompt(T("groupName"));if(name==null||!name.trim())return;
    name=name.trim();var dest=it.dest;
    enqueue({label:T("groupQ",name),scope:it.dest,url:"/api/menu_groups?id="+encodeURIComponent(it.dest)+"&op=save&name="+encodeURIComponent(name),
      onDone:function(r){if(!r.id)return;var gs=cachedGroups(dest);if(gs&&!gs.some(function(x){return x.id===r.id;}))gs.push({id:r.id,name:name,paths:[]});
        if(item!==it)return;$("itGroup").add(new Option(name,r.id));$("itGroup").value=r.id;paintDirty();}});
  }
  function compatOverride(box){
    var it=item;if(!it)return;
    var enabled=box.checked,v=it.v;v.compatibleOverride=enabled;
    enqueue({key:"compat:"+v.guid,label:T("compatQ",it.d.name),refresh:"catalog",
      url:"/api/compatibility_override?guid="+encodeURIComponent(v.guid)+"&enabled="+(enabled?1:0),
      onFail:function(){v.compatibleOverride=!enabled;if(item===it&&it.v===v)$("itCompat").checked=!enabled;}});
  }
  function aiName(button,d){
    if(!busyButton(button,true))return;
    api("/api/name?id="+encodeURIComponent(d.id)).then(function(r){
      if(!r||!r.ok||!r.job)throw new Error(r&&r.message||LT("detail.ai.fail"));
      return new Promise(function(resolve,reject){(function poll(){api("/api/nameResult?job="+encodeURIComponent(r.job)).then(function(q){
        if(q&&q.pending){setTimeout(poll,1000);return;}if(q&&q.ok)resolve(q);else reject(new Error(q&&q.message||LT("detail.ai.fail")));
      }).catch(reject);})();});
    }).then(function(q){toast(q.message,"ok");detailCache.clear();loadCatalog(false,true);openItem(d.id);})
      .catch(function(error){toast(error.message,"err");busyButton(button,false);});
  }

  /* ---------- Fit ---------- */
  var fit=null;
  function openFit(){
    var it=item;if(!it||!it.memb)return;
    if($("itemDlg").open)$("itemDlg").close();
    fit={it:it,guid:it.v.guid,dest:it.dest,name:it.d.name,variant:variantLabel(it.variants,it.v,it.i),data:null,rows:[],saved:"",toggles:it.savedToggles,togglesMixed:it.savedMixed,busy:false};
    var node=$("fit");node.hidden=false;
    node.innerHTML='<header class="fit-head"><button type="button" class="btn btn-ghost sm" id="fitBack">'+icon("i-back")+'<span>'+esc(T("wardrobe"))+'</span></button>'+(multi?tape(fit.dest):'')+
      '<span class="ttl">'+esc(fit.name)+' <span class="sub">'+esc(fit.variant)+'</span></span><span class="fit-status" id="fitStatus" role="status" aria-live="polite"></span>'+
      '<button type="button" class="btn btn-ghost" id="fitDiscard" disabled>'+esc(T("discard"))+'</button><button type="button" class="btn btn-primary" id="fitApply" disabled>'+esc(T("apply"))+'</button></header>'+
      '<div class="fit-body"><div class="big" id="fitBig"></div><div class="fit-main" id="fitMain"><div class="loading">'+spinner()+'<span>'+esc(T("loading"))+'</span></div></div></div>';
    previews.bind($("fitBig"),fit.guid,{priority:0,detail:true,requireHi:true});
    $("fitBack").onclick=function(){closeFit();};
    $("fitDiscard").onclick=function(){loadFit();};
    $("fitApply").onclick=applyFit;
    loadFit();
  }
  function closeFit(force){
    if(!fit){$("fit").hidden=true;return;}
    if(!force&&(fit.busy||(fitDirty()&&!confirm(T("discardChanges")))))return;
    fit=null;$("fit").hidden=true;$("fit").innerHTML="";
    if(item&&!$("itemDlg").open)$("itemDlg").showModal();
  }
  async function loadFit(){
    var f=fit;if(!f)return;
    try{
      var r=await api("/api/item_parts?guid="+encodeURIComponent(f.guid)+"&target="+encodeURIComponent(f.dest),{method:"GET"});
      if(fit!==f)return;
      if(!r||!r.ok)throw new Error(r&&r.message||LT("parts.loadFailed"));
      f.data=r;f.rows=[];
      r.parts.forEach(function(p){p.shapes.forEach(function(s){f.rows.push({mesh:s.mesh,shape:s.shape,value:Number(s.value)||0,mode:s.delete?"hide":"set",part:p.key,label:""});});});
      (r.sliders||[]).forEach(function(s){f.rows.push({mesh:s.mesh,shape:s.shape,value:Number(s.value)||0,mode:"slider",part:"",label:s.label||""});});
      f.saved=JSON.stringify(fitPayload());f.toggles=f.it.savedToggles;f.togglesMixed=f.it.savedMixed;f.savedToggles=f.toggles;
      paintFit();
    }catch(error){
      if(fit!==f)return;
      $("fitMain").innerHTML='<div class="loading"><span>'+esc(error.message)+'</span><button type="button" class="btn sm" id="fitRetry">'+esc(T("retry"))+'</button></div>';
      $("fitRetry").onclick=loadFit;
    }
  }
  function fitMeshes(mode){var d=fit.data;return mode==="slider"?d.meshes.concat(d.itemMeshes||[]):d.meshes;}
  function fitAllMeshes(){return fit.data.meshes.concat(fit.data.itemMeshes||[]);}
  function fitPayload(){
    var d=fit.data,parts=d.parts.map(function(p){return {key:p.key,worn:p.worn?1:0,shapes:[]};}),sliders=[];
    fit.rows.filter(function(r){return r.shape;}).forEach(function(r){
      if(r.mode==="slider"){sliders.push({mesh:r.mesh,shape:r.shape,label:r.label||"",value:r.value});return;}
      var part=parts.find(function(p){return p.key===r.part;})||parts[0];
      part.shapes.push({mesh:r.mesh,shape:r.shape,value:r.mode==="hide"?0:r.value,delete:r.mode==="hide"?1:0});
    });
    return {sync:d.sync?1:0,syncMesh:"",parts:parts,sliders:sliders};
  }
  function fitDirty(){return !!(fit&&fit.data)&&(JSON.stringify(fitPayload())!==fit.saved||fit.toggles!==fit.savedToggles);}
  function paintFitDirty(){var d=fitDirty();$("fitApply").disabled=!d||fit.busy;$("fitDiscard").disabled=!d||fit.busy;if(d)R.text($("fitStatus"),T("unsaved"));else if(!fit.busy)R.text($("fitStatus"),"");}
  function opt(value,text,selected){return '<option value="'+esc(value)+'"'+(selected?" selected":"")+'>'+esc(text)+'</option>';}
  function paintFit(){
    var f=fit,d=f.data,named=d.parts.filter(function(p){return p.key;}),all=fitAllMeshes(),multiMesh=all.length>1;
    var radials=f.rows.filter(function(r){return r.mode==="slider";}).length;
    var lists=all.map(function(m,i){return '<datalist id="fitShapes'+i+'">'+m.shapes.map(function(n){return '<option value="'+esc(n)+'">';}).join("")+'</datalist>';}).join("");
    function listFor(path){var i=all.findIndex(function(m){return m.path===path;});return "fitShapes"+Math.max(0,i);}
    function row(r,i){
      var slider=r.mode==="slider",hide=r.mode==="hide",meshes=fitMeshes(r.mode);
      return '<tr data-row="'+i+'">'+
        '<td><input data-f="shape" list="'+listFor(r.mesh)+'" value="'+esc(r.shape)+'" placeholder="Shrink_Chest" aria-label="'+esc(T("blendshape"))+'"></td>'+
        (multiMesh?'<td>'+(meshes.length>1?'<select data-f="mesh" aria-label="'+esc(T("mesh"))+'">'+meshes.map(function(m){return opt(m.path,m.name,m.path===r.mesh);}).join("")+'</select>':'<span class="sub">'+esc((meshes[0]||{}).name||"")+'</span>')+'</td>':'')+
        '<td><select data-f="mode" aria-label="'+esc(T("mode"))+'">'+opt("set",T("modeSet"),r.mode==="set")+opt("hide",T("modeDelete"),hide)+opt("slider",T("modeRadial"),slider)+'</select></td>'+
        '<td class="v">'+(hide?'<span class="sub">—</span>':'<div class="val"><input type="range" min="0" max="100" step="1" data-f="value" value="'+Math.round(r.value)+'" aria-label="'+esc(T("value"))+'"><output>'+Math.round(r.value)+'</output></div>')+'</td>'+
        '<td>'+(slider?'<input data-f="label" value="'+esc(r.label)+'" maxlength="40" placeholder="'+esc(T("radialName"))+'" aria-label="'+esc(T("radialName"))+'">':
          '<select data-f="part" aria-label="'+esc(T("whileW"))+'">'+opt("",T("whileWorn"),!r.part)+named.map(function(p){return opt(p.key,p.name,p.key===r.part);}).join("")+'</select>')+'</td>'+
        '<td class="x"><button type="button" class="btn btn-ghost icon-btn sm" data-a="remove" aria-label="'+esc(T("remove"))+'">'+icon("i-x")+'</button></td></tr>';
    }
    var hasMesh=d.meshes.length||(d.itemMeshes||[]).length;
    $("fitMain").innerHTML=lists+
      (named.length?'<section class="fit-sec"><h2><span>'+esc(T("parts"))+'</span><label>'+esc(T("partToggles"))+'<input type="checkbox" class="sw" id="fitToggles"></label></h2><div class="parts">'+named.map(function(p){
        var i=d.parts.indexOf(p);return '<label class="part"><input type="checkbox" data-part="'+i+'"'+(p.worn?" checked":"")+'><span>'+esc(p.name)+'</span></label>';
      }).join("")+'</div></section>':'<section class="fit-sec"><h2><span>'+esc(T("partToggles"))+'</span><label><input type="checkbox" class="sw" id="fitToggles"></label></h2></section>')+
      (d.meshes.length?'<section class="fit-sec"><h2><span>'+esc(T("blendshapeSync"))+(d.syncCandidates?' <span class="sub">'+d.syncCandidates+'</span>':'')+'</span><label><input type="checkbox" class="sw" id="fitSync"'+(d.sync?" checked":"")+'></label></h2></section>':'')+
      '<section class="fit-sec"><h2><span>'+esc(T("shapeChanges"))+'</span></h2>'+
        (hasMesh?(f.rows.length?'<table class="shape-table"><thead><tr><th>'+esc(T("blendshape"))+'</th>'+(multiMesh?'<th>'+esc(T("mesh"))+'</th>':'')+'<th>'+esc(T("mode"))+'</th><th>'+esc(T("value"))+'</th><th>'+esc(T("whileW"))+'</th><th></th></tr></thead><tbody>'+f.rows.map(row).join("")+'</tbody></table>':'')+
          '<div class="shape-foot"><button type="button" class="btn" data-a="add">'+icon("i-plus")+'<span>'+esc(T("add"))+'</span></button><span class="sub">'+(radials?esc(T(radials===1?"radial1":"radials",radials,radials*8)):'')+(d.copies>1?(radials?" · ":"")+esc(T("copies",d.copies)):'')+'</span></div>'
        :'<p class="sub">'+esc(T("noMesh"))+'</p>')+
      '</section>';
    var toggles=$("fitToggles");if(toggles){toggles.checked=f.toggles;toggles.indeterminate=f.togglesMixed&&f.toggles===f.savedToggles;}
    paintFitDirty();
  }
  $("fit").addEventListener("input",function(event){
    var f=fit,t=event.target;if(!f||!f.data)return;
    if(t.id==="fitSync"){f.data.sync=t.checked?1:0;paintFitDirty();return;}
    if(t.id==="fitToggles"){f.toggles=t.checked;paintFitDirty();return;}
    if(t.dataset.part!=null){f.data.parts[Number(t.dataset.part)].worn=t.checked?1:0;paintFitDirty();return;}
    var tr=t.closest("tr[data-row]");if(!tr)return;var r=f.rows[Number(tr.dataset.row)],field=t.dataset.f;
    if(field==="value"){r.value=Number(t.value);tr.querySelector("output").textContent=Math.round(r.value);}
    else if(field==="shape")r.shape=t.value.trim();
    else if(field==="label")r.label=t.value;
    paintFitDirty();
  });
  $("fit").addEventListener("change",function(event){
    var f=fit,t=event.target,tr=t.closest("tr[data-row]");if(!f||!f.data||!tr)return;
    var r=f.rows[Number(tr.dataset.row)],field=t.dataset.f;
    if(field==="mode"){r.mode=t.value;if(r.mode==="slider")r.part="";if(!fitMeshes(r.mode).some(function(m){return m.path===r.mesh;}))r.mesh=fitMeshes(r.mode)[0].path;}
    else if(field==="mesh")r.mesh=t.value;
    else if(field==="part")r.part=t.value;
    else return;
    paintFit();var again=$("fitMain").querySelector('tr[data-row="'+tr.dataset.row+'"] [data-f="'+field+'"]');if(again)again.focus();
  });
  $("fit").addEventListener("click",function(event){
    var f=fit,b=event.target.closest("[data-a]");if(!f||!f.data||!b)return;
    if(b.dataset.a==="add"){
      var first=f.data.meshes[0]||(f.data.itemMeshes||[])[0];if(!first)return;
      f.rows.push({mesh:first.path,shape:"",value:f.data.meshes.length?100:50,mode:f.data.meshes.length?"set":"slider",part:"",label:""});
      paintFit();var inputs=$("fitMain").querySelectorAll('[data-f="shape"]');if(inputs.length)inputs[inputs.length-1].focus();
    }else if(b.dataset.a==="remove"){f.rows.splice(Number(b.closest("tr").dataset.row),1);paintFit();}
  });
  // Saved on screen at once; both writes queue in order, and editing stays open.
  function applyFit(){
    var f=fit;if(!f||!fitDirty())return;
    var payload=JSON.stringify(fitPayload()),partsChanged=payload!==f.saved,togglesChanged=f.toggles!==f.savedToggles;
    var before={saved:f.saved,toggles:f.savedToggles},left=(partsChanged?1:0)+(togglesChanged?1:0),failed=false;
    f.saved=payload;f.savedToggles=f.toggles;paintFitDirty();R.text($("fitStatus"),T("qSaving"));
    function settled(error){
      if(error){failed=true;if(fit===f){f.saved=before.saved;f.savedToggles=before.toggles;paintFitDirty();R.text($("fitStatus"),error.message||T("failed"));}return;}
      if(--left>0||failed)return;
      installedSignature="";
      if(fit===f&&!fitDirty())R.text($("fitStatus"),T("saved"));
    }
    if(partsChanged)enqueue({key:"fit:"+f.guid+":"+f.dest,label:T("fitQ",f.name),scope:f.dest,
      url:"/api/item_parts?op=save&guid="+encodeURIComponent(f.guid)+"&target="+encodeURIComponent(f.dest)+"&data="+encodeURIComponent(payload),
      onDone:function(){settled();},onFail:settled});
    if(togglesChanged){
      var on=f.toggles;
      if(f.it.memb){f.it.memb.partToggles=on?1:0;f.it.memb.partTogglesMixed=0;}f.it.savedToggles=on;f.it.savedMixed=false;
      enqueue({key:"settings:"+f.guid+":"+f.dest,label:T("settingsQ",f.name),scope:f.dest,
        url:"/api/item_settings?guid="+encodeURIComponent(f.guid)+"&target="+encodeURIComponent(f.dest)+"&toggles="+(on?1:0),
        onDone:function(){settled();},onFail:settled});
    }
  }

  /* ---------- Upload state and look actions ---------- */
  var batchState=null,batchStateAt=0;
  function loadBatchState(force){
    if(!force&&batchState&&Date.now()-batchStateAt<8000)return Promise.resolve(batchState);
    var readAt=Date.now();
    return api("/api/batch_state",{method:"GET",timeout:30000}).then(function(d){if(d&&d.ok){batchState=d;batchStateAt=Date.now();syncPicked(readAt);if(multi){paintRail();paintWearing();}}return batchState;}).catch(function(){return batchState;});
  }
  // Shows a look on the scene avatar. The current one is shown again, e.g. after the scene was changed by hand.
  function showInUnity(id){
    if(multi&&id!==scope){selectLook(id);return;}
    enqueue({key:"show",label:LT("ui.show.in.unity")+" · "+lookName(id),url:"/api/preset_show?id="+encodeURIComponent(realLook(id))});
  }
  function playTest(id){
    enqueue({key:"play",label:LT("ui.test.in.play.mode")+" · "+lookName(id),url:"/api/preset_play?id="+encodeURIComponent(realLook(id))});
  }
  function lookMenu(anchor,id){
    if(id==="common")return;
    var bp=batchPreset(realLook(id)),shared=!!(bp&&(bp.sharedScenes||[]).length);
    showMenu(anchor,[{label:LT("ui.show.in.unity"),act:function(){showInUnity(id);}},{label:LT("ui.test.in.play.mode"),act:function(){playTest(id);}},"hr",
      {label:T("photoStudio"),act:function(){openStudio(id);}},{label:T("rename"),act:function(){selectLook(id);startRename(id);}},{label:T("copyTo"),act:function(){openCopy([id]);}},"hr",
      {label:T("useOther"),act:function(){openLinks(id);}}].concat(shared?[{label:T("separate"),act:function(){separateLook(id);}}]:[]).concat(["hr",{label:T("del"),danger:true,act:function(){
        if(!confirm(T("deleteLook",lookName(id))))return;
        enqueue({label:T("deleteQ",lookName(id)),look:{id:id,del:true},url:"/api/preset_delete?id="+encodeURIComponent(id),onDone:function(){refreshState();}});
        picked.delete(id);delete includeWant[id];savePicked();
        if(scope===id){closeItem(true);moveScope("common");}
      }}]));
  }

  /* ---------- Photos ---------- */
  // The look's picture with the two things people do to it: take it again, or open the studio.
  var photoBusy={},photoRun=null;
  function paintPhotoBlock(box,id){
    if(!box)return;
    if(id==="common"||!(S&&S.avatarInstanceId)){box.hidden=true;return;}
    box.hidden=false;
    if(!box.firstChild){
      box.classList.add("photo-block");
      box.innerHTML='<button type="button" class="ph-well"><span class="ph-pic"></span><span class="ph-wait" hidden>'+spinner()+'</span></button><div class="ph-acts"><button type="button" class="btn sm" data-p="take">'+icon("i-camera")+'<span></span></button><button type="button" class="btn btn-ghost sm" data-p="studio"></button></div>';
      box.onclick=function(e){var b=e.target.closest("button");if(!b||b.disabled)return;if(b.dataset.p==="take")takePhoto(box._look);else openStudio(box._look);};
    }
    box._look=id;var bp=batchPreset(realLook(id)),busy=!!photoBusy[realLook(id)],take=box.querySelector('[data-p="take"]'),well=box.querySelector(".ph-well"),off=!connected||(S&&S.bridgeOnline===false);
    paintLookPic(box.querySelector(".ph-pic"),id,null,"row");
    well.setAttribute("aria-label",T("photoStudio")+" · "+lookName(id));well.disabled=off;
    box.querySelector(".ph-wait").hidden=!busy;take.disabled=busy||off||!!photoRun;take.hidden=!!(bp&&bp.ownPicture);
    R.text(take.querySelector("span"),busy?T("taking"):retakes(bp)?T("retake"):T("takePhoto"));
    var st=box.querySelector('[data-p="studio"]');st.disabled=off;st.classList.toggle("btn-ghost",!take.hidden);R.text(st,T("photoStudio"));
  }
  function retakes(bp){return bp&&bp.cover&&!bp.ownPicture&&bp.thumbSource==="image"?bp.cover:"";}
  function shootLook(id){
    return api("/api/look_photo_take?id="+encodeURIComponent(id)+"&retake="+encodeURIComponent(retakes(batchPreset(id))),{timeout:180000}).then(function(r){if(!r||!r.ok)throw new Error(r&&r.message||T("shotFailed"));return r;});
  }
  function takePhoto(id){
    // A photo shows the look as Unity has it, so changes on their way go first.
    var key=realLook(id);photoBusy[key]=1;paintWearing();if(currentView==="looks")paintInsp();
    return outboxSettled().then(function(){delete photoBusy[key];key=realLook(id);photoBusy[key]=1;paintWearing();return loadBatchState(true);}).then(function(){return shootLook(key);}).then(function(){return loadBatchState(true);})
      .catch(function(e){toast(e.message,"err");}).then(function(){delete photoBusy[key];paintWearing();if(currentView==="looks")paintInsp();});
  }
  // Several looks, one after the other. The user's own pictures stay.
  async function takePhotos(ids,progress){
    if(photoRun||!ids.length)return;
    photoRun={at:0,total:ids.length};
    var done=0,kept=0,failed=0,why="";
    try{
      await outboxSettled();await loadBatchState(true);
      for(var i=0;i<ids.length;i++){
        var id=realLook(ids[i]),bp=batchPreset(id);photoRun.at=i+1;
        if(bp&&bp.ownPicture){kept++;continue;}
        photoBusy[id]=1;paintStatus();if(progress)progress(i+1,ids.length);
        try{var r=await shootLook(id);done++;if(bp){bp.cover=r.file;bp.coverX=bp.coverY=.5;bp.coverZoom=1;bp.thumbSource="image";}}catch(e){failed++;why=e.message;}
        delete photoBusy[id];paintRail();paintWearing();
      }
    }finally{photoRun=null;}
    await loadBatchState(true);paintStatus();paintWearing();
    toast([T("photosDone",done),kept?T("photosKept",kept):"",failed?T("photosFailed",failed)+" "+why:""].filter(Boolean).join(" "),failed?"err":"ok");
  }
  var studio=window.WardrobePhotoStudio.create({dialog:$("thumbDlg"),api:api,T:T,esc:esc,icon:icon,spinner:spinner,toast:toast,settled:outboxSettled,transient:transientError,cropWindow:cropWindow,placeCrop:placeCrop,bindCrops:bindCrops,photoImg:photoImg,
    prepareImage:prepareThumbImage,lookName:lookName,lookLabel:function(id){return tape(id);},changed:function(){return thumbChanged();},closed:function(){}});
  function openStudio(id){
    var stand=STAND_IN_ONE.test(id)&&!newLooks[id];
    (stand?outboxSettled():Promise.resolve()).then(function(){return studio.open(realLook(id));});
  }

  /* ---------- Which VRChat avatar a look updates ---------- */
  function linkHtml(bp){
    if(!bp)return "";
    if(bp.linkId)return '<div class="notice link-note"><span class="ev-copy"><span>'+esc(T("linkFound",bp.linkScene||"—"))+'</span><span class="acts"><button type="button" class="btn sm" data-a="linkyes">'+esc(T("useThatAvatar"))+'</button><button type="button" class="btn btn-ghost sm" data-a="linkno">'+esc(T("keepSeparate"))+'</button></span></span></div>';
    var scenes=bp.sharedScenes||[];if(!scenes.length)return "";
    return '<div class="insp-row"><span class="lbl">'+esc(T("sharedWith"))+'</span><span class="shared-scenes" title="'+esc(scenes.join(", "))+'">'+esc(scenes.join(", "))+'</span><button type="button" class="btn btn-ghost sm" data-a="separate">'+esc(T("separate"))+'</button></div>';
  }
  function linkLooks(ids,from){
    ids=ids.map(realLook);
    return new Promise(function(resolve){
      enqueue({label:T("linkQ",ids.length===1?lookName(ids[0]):T("selectedN",ids.length)),scope:ids.length===1?ids[0]:undefined,url:"/api/look_link?id="+encodeURIComponent(ids.join("\n"))+"&from="+encodeURIComponent(from),
        onDone:function(){loadBatchState(true).then(function(){paintLooks();resolve(true);});},onFail:function(){resolve(false);}});
    });
  }
  function separateLook(id){if(confirm(T("separateQ",lookName(id))))linkLooks([id],"");}
  function openLinks(id){
    var dlg=$("linkDlg");
    function frame(body){
      dlg.innerHTML='<div class="dlg-head"><h2 id="linkHeading">'+esc(T("useOtherTitle"))+'</h2>'+tape(id)+'</div><div class="dlg-body">'+body+'</div><div class="dlg-foot"><span class="grow"></span><button type="button" class="btn" id="linkClose">'+esc(T("cancel"))+'</button></div>';
      $("linkClose").onclick=function(){dlg.close();};
    }
    frame('<div class="loading">'+spinner()+'<span>'+esc(T("loading"))+'</span></div>');if(!dlg.open)dlg.showModal();
    outboxSettled().then(function(){return api("/api/look_links?id="+encodeURIComponent(realLook(id)),{method:"GET"});}).then(function(r){
      if(!dlg.open)return;if(!r||!r.ok)throw new Error(r&&r.message||T("loadError"));
      frame(r.links.length?r.links.map(function(l){return '<button type="button" class="target-row link-row" data-link="'+esc(l.id)+'"><span class="link-copy"><span class="nm">'+esc(l.name)+'</span><span class="sub">'+esc([l.avatar,l.scene].filter(Boolean).join(" · "))+'</span></span><span class="sub">'+esc(l.lastUpload||"")+'</span></button>';}).join(""):'<p class="empty-note">'+esc(T("noLinks"))+'</p>');
      dlg.querySelectorAll("[data-link]").forEach(function(b){b.onclick=function(){dlg.close();linkLooks([id],b.dataset.link);};});
    }).catch(function(e){if(dlg.open)frame('<p class="up-msg warn-t">'+esc(e.message)+'</p>');});
  }
  $("linkDlg").addEventListener("click",function(e){if(e.target===this)this.close();});

  /* ---------- Copy looks to another avatar ---------- */
  // Unity installs each item again on the target, picking the variant made for its base when needed.
  var copy={ids:[],target:"",existing:"new",review:null,error:"",flight:0};
  function copyTargets(){var cur=S&&S.avatarInstanceId;return ((S&&S.sceneTargets)||[]).filter(function(t){return t.id!==cur;});}
  function openCopy(ids){
    ids=ids.filter(function(id){return id!=="common";});if(!ids.length)return;
    var targets=copyTargets();
    copy.ids=ids;copy.review=null;copy.error="";
    if(!targets.some(function(t){return String(t.id)===copy.target;}))copy.target=targets.length?String(targets[0].id):"";
    var dlg=$("copyDlg");if(!dlg.open)dlg.showModal();
    paintCopy();loadCopyReview();
  }
  function copyQuery(){return "ids="+encodeURIComponent(copy.ids.map(realLook).join("\n"))+"&target="+encodeURIComponent(copy.target)+"&existing="+copy.existing;}
  function loadCopyReview(){
    if(!copy.target)return;
    var flight=++copy.flight;copy.review=null;copy.error="";paintCopy();
    // Reviews what Unity has after the changes already queued (a new look, a wear).
    outboxSettled().then(function(){
      if(flight!==copy.flight)return;
      api("/api/looks_copy_review?"+copyQuery(),{method:"GET",timeout:60000}).then(function(r){
        if(flight!==copy.flight)return;
        if(!r||!r.ok)throw new Error(r&&r.message||T("loadError"));
        copy.review=r;paintCopy();
      }).catch(function(error){if(flight===copy.flight){copy.error=error.message;paintCopy();}});
    });
  }
  function copyCounts(look){
    var c={same:0,variant:0,missing:0,already:0};(look.items||[]).forEach(function(i){c[i.status]=(c[i.status]||0)+1;});return c;
  }
  function paintCopy(){
    var dlg=$("copyDlg"),targets=copyTargets(),r=copy.review,n=copy.ids.length;
    var title=n===1?T("copyLook",lookName(copy.ids[0])):T("copyLooks",n);
    var body;
    if(!targets.length)body='<p class="up-msg">'+esc(T("noOtherAvatar"))+'</p>';
    else{
      body='<div class="insp-row"><label class="lbl" for="copyTarget">'+esc(T("toAvatar"))+'</label><select id="copyTarget">'+targets.map(function(t){
          return '<option value="'+esc(t.id)+'"'+(String(t.id)===copy.target?" selected":"")+'>'+esc(t.name)+'</option>';}).join("")+'</select></div>'+
        '<div class="insp-row"><span class="lbl">'+esc(T("sameName"))+'</span><div class="seg" role="group" aria-label="'+esc(T("sameName"))+'"><button type="button" data-ex="new" class="'+(copy.existing==="new"?"on":"")+'" aria-pressed="'+(copy.existing==="new")+'">'+esc(T("addNew"))+'</button><button type="button" data-ex="merge" class="'+(copy.existing==="merge"?"on":"")+'" aria-pressed="'+(copy.existing==="merge")+'">'+esc(T("addTo"))+'</button></div></div>';
      if(copy.error)body+='<p class="up-msg warn-t" role="status">'+esc(copy.error)+'</p>';
      else if(!r)body+='<div class="loading">'+spinner()+'<span>'+esc(T("checking"))+'</span></div>';
      else body+=r.looks.map(function(look){
        var c=copyCounts(look),bits=[itemsText((look.items||[]).length)];
        if(c.variant)bits.push(T("otherVariantN",c.variant));
        if(c.already)bits.push(T("alreadyN",c.already));
        var issues=(look.items||[]).filter(function(i){return i.status!=="same";});
        return '<div class="copy-look"><div class="up-row">'+tape(look.id,look.name)+(look.exists?'<span class="pill">'+esc(T("exists"))+'</span>':'')+
          '<span class="st'+(c.missing?" warn-t":"")+'">'+esc(bits.join(" · "))+(c.missing?' · '+esc(T("cantCopyN",c.missing)):'')+'</span></div>'+
          (issues.length?'<details class="copy-issues"><summary class="sub">'+esc(T("details"))+'</summary>'+issues.map(function(i){
            var what=i.status==="variant"?T("useVariant",i.variant):i.status==="already"?T("alreadyThere"):T("noVariant");
            return '<div class="copy-item"><span class="nm">'+esc(i.name)+'</span><span class="sub'+(i.status==="missing"?" warn-t":"")+'">'+esc(what)+'</span></div>';
          }).join("")+'</details>':'')+'</div>';
      }).join("");
    }
    var ready=!!(targets.length&&r&&!copy.error);
    dlg.innerHTML='<div class="dlg-head"><h2 id="copyHeading">'+esc(title)+'</h2></div><div class="dlg-body">'+body+'</div>'+
      '<div class="dlg-foot"><span class="grow"></span><button type="button" class="btn btn-ghost" id="copyCancel">'+esc(T("cancel"))+'</button><button type="button" class="btn btn-primary" id="copyGo"'+(ready?"":" disabled")+'>'+esc(T("copyBtn"))+'</button></div>';
    $("copyCancel").onclick=function(){copy.flight++;dlg.close();};
    if($("copyTarget"))$("copyTarget").onchange=function(){copy.target=this.value;loadCopyReview();};
    dlg.querySelectorAll("[data-ex]").forEach(function(b){b.onclick=function(){if(copy.existing===b.dataset.ex)return;copy.existing=b.dataset.ex;loadCopyReview();};});
    $("copyGo").onclick=commitCopy;
  }
  function commitCopy(){
    var t=copyTargets().find(function(x){return String(x.id)===copy.target;});if(!t||!copy.review)return;
    var q=copyQuery(),n=copy.ids.length,name=t.name;
    // Unity does the work in the background; the page stays usable.
    enqueue({label:T("copyQ",name),url:"/api/looks_copy?"+q,
      onDone:function(r){
        var msg=T("copied",r.looks||n,r.target||name);
        if(r.missing)msg+=" · "+T("notCopiedN",r.missing);
        toast(msg,"ok");
      }});
    $("copyDlg").close();
  }

  /* ---------- Upload looks: review, queue, result ---------- */
  var upload={running:false,step:"review",ids:[],rows:[],picked:new Set(),consent:false,job:"",q:{},timer:0,message:"",results:null,snapshot:""};
  function reviewRows(state,ids){
    return ids.map(function(id){
      var p=(state.presets||[]).find(function(x){return x.id===id;}),error="";
      if(!p)error=T("missing");
      else{
        var platforms=[p.win?"Windows":"",p.and?"Android":"",p.ios?"iOS":""].filter(Boolean),bp=String(p.blueprintId||"").trim();
        if(!platforms.length)error=T("noPlatform");
        else if(bp&&!/^avtr_[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(bp))error=T("invalidId");
      }
      return {id:id,name:p?p.name:lookName(id),error:error,platforms:p?[p.win?"Windows":"",p.and?"Android":"",p.ios?"iOS":""].filter(Boolean):[],blueprint:p?String(p.blueprintId||"").trim():""};
    });
  }
  function uploadBlocker(){
    if(S&&S.sdkUploadReady===false)return T("blockSdk");
    return "";
  }
  async function openUpload(ids){
    var dlg=$("uploadDlg");
    if(!dlg.open)dlg.showModal();
    if(upload.running){upload.step="queue";paintUpload();return;}
    dlg.innerHTML='<div class="dlg-head"><h2 id="uploadHeading">'+esc(T("upload"))+'</h2></div><div class="dlg-body"><div class="loading">'+spinner()+'<span>'+esc(T("checking"))+'</span></div></div>';
    // Open on the state we already have; commitUpload reads it again before anything is sent.
    var cached=batchState&&Date.now()-batchStateAt<120000;
    var state=cached?batchState:await loadBatchState(true);
    if(!state){dlg.querySelector(".dlg-body").innerHTML='<p class="up-msg warn-t">'+esc(T("loadError"))+'</p>';return;}
    if(cached)loadBatchState(true).then(function(fresh){
      if(!fresh||fresh===state||!dlg.open||upload.step!=="review"||upload.ids!==ids)return;
      var rows=reviewRows(fresh,ids);if(JSON.stringify(rows)===JSON.stringify(upload.rows))return;
      upload.rows=rows;rows.forEach(function(r){if(r.error)upload.picked.delete(r.id);});paintUpload();
    });
    // A job may already be running (another tab, or a reload). Follow it; never resend.
    var active=await api("/api/batch_job",{method:"GET"}).catch(function(){return null;});
    if(active&&active.job&&!active.done){followJob(active.job,[]);return;}
    if(!ids)ids=(state.presets||[]).filter(function(p){return p.include;}).map(function(p){return p.id;});
    if(!ids.length)ids=(state.presets||[]).map(function(p){return p.id;});
    upload.ids=ids;upload.rows=reviewRows(state,ids);upload.picked=new Set(upload.rows.filter(function(r){return !r.error;}).map(function(r){return r.id;}));
    upload.release=state.defaults&&state.defaults.release==="public"?"public":"private";
    upload.restartOn=!!state.restartEnabled;upload.restartGb=state.restartGb||0;upload.restartAuto=state.restartAutoGb||0;upload.memoryGb=state.memoryGb||0;
    upload.step="review";upload.consent=false;upload.message="";upload.results=null;
    paintUpload();
  }
  // Two things worth fixing before an upload: looks that would create a second avatar, and looks with no photo.
  function linkable(u){return u.ids.filter(function(id){var p=batchPreset(id);return p&&p.linkId;});}
  function photoless(u){return u.ids.filter(function(id){var p=batchPreset(id);return p&&!p.cover&&!u.rows.some(function(r){return r.id===id&&r.error;});});}
  function uploadNotes(u){
    var links=linkable(u).length,bare=photoless(u).length;
    function note(text,id,label){return '<div class="notice up-note"><span class="grow">'+esc(text)+'</span><button type="button" class="btn sm" id="'+id+'"'+(photoRun?" disabled":"")+'>'+esc(label)+'</button></div>';}
    return (links?note(links===1?T("linkFoundOne"):T("linkFoundN",links),"upLink",T("useThatAvatar")):"")+(bare?note(bare===1?T("noPhotoOne"):T("noPhotoN",bare),"upPhotos",bare===1?T("takePhoto"):T("takePhotos")):"");
  }
  function rowThumb(id){var it=scopedItems(id)[0];return it?it.guid:"";}
  function paintUpload(){
    var dlg=$("uploadDlg"),u=upload,html="";
    function thumb(id){return '<span class="thumb-s" data-thumbid="'+esc(rowThumb(id))+'"></span>';}
    if(u.step==="review"){
      var n=u.picked.size,blocker=uploadBlocker()||u.message;
      html='<div class="dlg-head"><h2 id="uploadHeading">'+esc(u.ids.length===1?T("uploadLook"):T("uploadLooks",u.ids.length))+'</h2></div><div class="dlg-body">'+uploadNotes(u)+
        '<label class="consent restart"><input type="checkbox" id="upRestart"'+(u.restartOn?" checked":"")+'><span><strong>'+esc(T("restartHigh"))+'</strong><span class="sub">'+esc(T("restartSub",u.restartGb||u.restartAuto,u.memoryGb))+'</span></span><input type="number" id="upRestartGb" min="6" max="512" step="1" aria-label="'+esc(T("restartGb"))+'" placeholder="'+esc(String(u.restartAuto||""))+'" value="'+(u.restartGb||"")+'"'+(u.restartOn?"":" disabled")+'></label>'+
        u.rows.map(function(r){
          var status=r.error||[r.blueprint?T("updateU"):T("newU")].concat(r.platforms.length?[r.platforms.join(", ")]:[]).join(" · ");
          return '<label class="up-row'+(r.error?" err":"")+'"><input type="checkbox" data-id="'+esc(r.id)+'"'+(u.picked.has(r.id)?" checked":"")+(r.error?" disabled":"")+'>'+(r.error?thumb(r.id):thumbWell(r.id,true))+tape(r.id,r.name)+'<span class="st">'+esc(status)+'</span></label>';
        }).join("")+
        '<label class="consent"><input type="checkbox" id="upConsent"'+(u.consent?" checked":"")+'><span><strong>'+esc(T("rights"))+'</strong><span class="sub">'+esc(T("rightsSub"))+'</span></span></label>'+
        (blocker?'<p class="up-msg warn-t" role="status">'+esc(blocker)+'</p>':'')+
        '</div><div class="dlg-foot"><span class="sub grow">'+esc(T(u.release))+'</span><button type="button" class="btn btn-ghost" id="upCancel">'+esc(T("cancel"))+'</button><button type="button" class="btn btn-primary" id="upGo"'+(!n||!u.consent||uploadBlocker()?" disabled":"")+'>'+esc(T("uploadN",n))+'</button></div>';
    }else{
      var q=u.q||{},total=q.total||u.order.length||1,index=q.index||0,doneAll=!!q.done;
      var rows=u.order.length?u.order:[{id:"",name:q.current||T("working")}];
      var okCount=doneAll?(u.results?rows.filter(function(r){return u.results[r.id]!=="failed";}).length:(q.ok?rows.length:0)):Math.min(index,rows.length);
      html='<div class="dlg-head"><h2 id="uploadHeading">'+esc(doneAll?T("resultN",okCount,rows.length):T("uploadingN",Math.min(index+1,total),total))+'</h2></div><div class="dlg-body">'+
        rows.map(function(r,i){
          var st,right;
          if(doneAll){var failed=u.results?u.results[r.id]==="failed":!q.ok,why=failed&&u.reasons&&u.reasons[r.name];st=failed?T("failed"):T("done");right='<span class="st'+(failed?" warn-t":" ok-t")+'"'+(why?' title="'+esc(why)+'"':'')+'>'+esc(st)+'</span>';}
          else if(i<index)right='<span class="st ok-t">'+esc(T("done"))+'</span>';
          else if(i===index){var p=Number(q.uploadProgress),known=Number.isFinite(p)&&p>=0;right='<span class="st">'+esc(q.stage||T("working"))+'</span><div class="bar'+(known?"":" indet")+'"><div style="width:'+(known?Math.round(Math.min(1,p)*100):0)+'%"></div></div>';}
          else right='<span class="st">'+esc(T("queued"))+'</span>';
          return '<div class="up-row">'+(r.id?thumb(r.id)+tape(r.id,r.name):'<strong>'+esc(r.name)+'</strong>')+right+'</div>';
        }).join("")+
        (q.restarts?'<p class="sub restarts">'+esc(T("restartN",q.restarts))+'</p>':'')+
        (doneAll&&q.message?'<details><summary class="sub">'+esc(T("log"))+'</summary><pre class="log">'+esc(q.message)+'</pre></details>':'')+
        '</div><div class="dlg-foot"><span class="grow"></span>'+
        (doneAll?((u.results&&Object.values(u.results).indexOf("failed")>=0)||!q.ok?'<button type="button" class="btn" id="upRetry">'+esc(T("retry"))+'</button>':'')+'<button type="button" class="btn btn-primary" id="upClose">'+esc(T("close"))+'</button>'
          :'<button type="button" class="btn btn-ghost" id="upHide">'+esc(T("close"))+'</button><button type="button" class="btn btn-danger" id="upCancelAll">'+esc(T("cancelAll"))+'</button>')+'</div>';
    }
    dlg.innerHTML=html;
    dlg.querySelectorAll("[data-thumbid]").forEach(function(n){if(n.dataset.thumbid)previews.observe(n,n.dataset.thumbid,{priority:2});});
    bindCrops(dlg);
    dlg.querySelectorAll("[data-thumb-look]").forEach(function(b){b.onclick=function(e){e.preventDefault();e.stopPropagation();openStudio(b.dataset.thumbLook);};});
    if($("upLink"))$("upLink").onclick=function(){
      var ids=linkable(u);busyButton(this,true);
      linkLooks(ids,"suggested").then(function(){if(!dlg.open||u.step!=="review")return;u.rows=reviewRows(batchState,u.ids);paintUpload();});
    };
    if($("upPhotos"))$("upPhotos").onclick=function(){
      var b=this;b.disabled=true;takePhotos(photoless(u),function(n,of){R.text(b,T("photosN",n,of));}).then(function(){if(dlg.open&&u.step==="review")paintUpload();});
    };
    var go=$("upGo");
    if(u.step==="review"){
      dlg.querySelectorAll("input[data-id]").forEach(function(box){box.onchange=function(){if(box.checked)u.picked.add(box.dataset.id);else u.picked.delete(box.dataset.id);paintUpload();};});
      $("upConsent").onchange=function(){u.consent=this.checked;paintUpload();};
      $("upRestart").onchange=function(){u.restartOn=this.checked;paintUpload();};
      $("upRestartGb").onchange=function(){var v=parseInt(this.value,10);u.restartGb=v>0?Math.min(512,Math.max(6,v)):0;paintUpload();};
      $("upCancel").onclick=function(){dlg.close();};
      go.onclick=commitUpload;
    }else{
      if($("upClose"))$("upClose").onclick=function(){dlg.close();upload.step="review";upload.q={};};
      if($("upHide"))$("upHide").onclick=function(){dlg.close();};
      if($("upCancelAll"))$("upCancelAll").onclick=function(){var b=this;b.disabled=true;api("/api/batch_cancel").then(function(r){if(r&&r.message)toast(r.message,r.ok?"ok":"err");}).catch(function(e){toast(e.message,"err");b.disabled=false;});};
      if($("upRetry"))$("upRetry").onclick=function(){
        var b=this;b.disabled=true;
        var again=u.order.filter(function(x){return !u.results||u.results[x.id]==="failed";});
        if(!again.length){b.disabled=false;return;}
        startLookUpload(again);
      };
    }
  }
  // Updates the review's status line in place, keeping the busy button as it is.
  function paintUploadMessage(){
    var body=$("uploadDlg").querySelector(".dlg-body");if(!body)return;
    var m=body.querySelector(".up-msg");
    if(!upload.message){if(m)m.remove();return;}
    if(!m){m=document.createElement("p");m.className="up-msg";m.setAttribute("role","status");body.appendChild(m);}
    m.classList.remove("warn-t");R.text(m,upload.message);
  }
  async function commitUpload(){
    var u=upload,button=$("upGo");if(!button||button.disabled)return;
    var blocker=uploadBlocker();if(blocker){u.message=blocker;paintUpload();return;}
    busyButton(button,true);
    // Queued changes land first, so the upload carries them. No refusal, just a short wait.
    if(outboxActive().length||R.pendingWrites()){
      u.message=T("waitChanges",outboxActive().length||1);paintUploadMessage();
      await outboxSettled();
      while(R.pendingWrites())await new Promise(function(r){setTimeout(r,250);});
      u.message="";paintUploadMessage();
      if(!$("uploadDlg").open||u.step!=="review"){busyButton(button,false);return;}
    }
    var before=JSON.stringify(u.rows.filter(function(r){return u.picked.has(r.id);}));
    // Read again at commitment: never upload a changed Look using an old review.
    var state=await loadBatchState(true);
    if(!state){busyButton(button,false);u.message=T("loadError");paintUpload();return;}
    if(state.batchActive){busyButton(button,false);u.message=T("blockBusy");paintUpload();return;}
    var rows=reviewRows(state,u.ids),now=JSON.stringify(rows.filter(function(r){return u.picked.has(r.id);}));
    if(now!==before){u.rows=rows;rows.forEach(function(r){if(r.error)u.picked.delete(r.id);});u.message=T("changedReview");paintUpload();return;}
    var order=rows.filter(function(r){return u.picked.has(r.id);}).map(function(r){return {id:r.id,name:r.name};});
    startLookUpload(order);
  }
  function startLookUpload(order){
    var u=upload,ids=order.map(function(r){return r.id;}),requestId=crypto.randomUUID().replace(/-/g,"");
    u.order=order;u.step="queue";u.q={index:0,total:order.length};u.running=true;u.results=null;u.reasons=null;paintUpload();paintWearing();paintStatus();
    api("/api/batch_upload_presets?ids="+encodeURIComponent(ids.join("\n"))+"&requestId="+encodeURIComponent(requestId)+"&autoRestart="+(u.restartOn?1:0)+"&restartGb="+(u.restartGb||0),{timeout:120000}).then(function(r){
      if(!r||!r.ok||!r.job)throw new Error(r&&r.message||T("failed"));
      followJob(r.job,order);
    }).catch(function(error){
      // Recover status only; never resend the upload command.
      if(error&&error.status){finishJob({done:1,ok:0,message:error.message});return;}
      followJob(requestId,order,true);
    });
  }
  function followJob(job,order,recovering){
    var u=upload;clearInterval(u.timer);
    u.job=job;u.running=true;u.step="queue";if(order&&order.length)u.order=order;else if(!u.order)u.order=[];
    if(!recovering)u.q=u.q&&u.q.index!=null?u.q:{index:0,total:u.order.length};
    var polling=false;
    function poll(){
      if(polling)return;polling=true;
      api("/api/batch_job?job="+encodeURIComponent(job),{method:"GET",timeout:15000}).then(function(q){
        if(upload.job!==job||!q)return;
        if(recovering&&!q.done&&q.job!==job)return;
        // A queue that came back after a Unity restart knows its own Looks.
        if(q.ids&&q.ids.length&&(!u.order||!u.order.length)){
          var fromJob=function(){u.order=q.ids.map(function(id){var p=batchPreset(id);return {id:id,name:p&&p.name||id};});};
          fromJob();
          // Names come from the Looks list; fetch it if this page has not loaded it yet.
          if(!batchPreset(q.ids[0]))loadBatchState(true).then(function(){if(upload.job!==job)return;fromJob();if($("uploadDlg").open)paintUpload();});
        }
        u.q=q;if(q.done){finishJob(q);return;}
        if($("uploadDlg").open)paintUpload();paintWearing();
      }).catch(function(){}).finally(function(){polling=false;});
    }
    u.timer=setInterval(poll,recovering?5000:2000);poll();
    if($("uploadDlg").open)paintUpload();paintWearing();paintStatus();
  }
  async function finishJob(q){
    var u=upload;clearInterval(u.timer);u.running=false;u.q=Object.assign({},q,{done:1});
    var state=await loadBatchState(true),failed=new Set(((state&&state.failed)||[]).map(function(f){return f.outfit;}));
    u.results={};u.reasons=failureReasons(q.message);
    // Look uploads report each Look; a Look that never finished (cancel, reload) did not upload.
    var perLook=q.perLook&&Array.isArray(q.uploadedIds),uploaded=new Set(perLook?q.uploadedIds:[]);
    (u.order||[]).forEach(function(r){u.results[r.id]=perLook?(uploaded.has(r.id)?"done":"failed"):(failed.has(r.name)||(!q.ok&&!failed.size)?"failed":"done");});
    var failedCount=Object.values(u.results).filter(function(v){return v==="failed";}).length;
    toast(q.ok?LT("upload.complete"):perLook&&failedCount?T("failedN",failedCount):(q.message||LT("upload.finishedErrors")),q.ok?"ok":"err");
    u.step="result";if($("uploadDlg").open)paintUpload();
    paintWearing();paintStatus();refreshState();
  }
  // "Could not upload:\nName: reason" lines from the job summary, by Look name.
  function failureReasons(message){
    var out={},text=String(message||""),at=text.indexOf("\nCould not upload:\n");
    if(at<0)return out;
    text.slice(at+19).split("\n").forEach(function(line){var i=line.indexOf(": ");if(i>0)out[line.slice(0,i)]=line.slice(i+2);});
    return out;
  }
  // Reattach to a server-owned upload after a reload.
  function reconnectUpload(){
    api("/api/batch_job",{method:"GET"}).then(function(q){if(q&&q.job&&!q.done&&!upload.running)followJob(q.job,[]);}).catch(function(){});
  }

  /* ---------- Pictures: 4:3 crops, drawn here with the same math Unity uses at upload time (Upload/OutfitThumbnails.cs) ---------- */
  function batchPreset(id){return batchState&&(batchState.presets||[]).find(function(p){return p.id===id;});}
  function cropWindow(w,h,zoom,cx,cy){
    zoom=Math.min(8,Math.max(1,Number(zoom)||1));var a=w/Math.max(1,h),f=4/3,u,v;
    if(a>f){u=f/a;v=1;}else{u=1;v=a/f;}u/=zoom;v/=zoom;
    cx=Math.min(1-u/2,Math.max(u/2,isFinite(cx)?cx:.5));cy=Math.min(1-v/2,Math.max(v/2,isFinite(cy)?cy:.5));
    return {u:u,v:v,cx:cx,cy:cy,zoom:zoom};
  }
  function placeCrop(img,crop){
    var w=img.naturalWidth,h=img.naturalHeight;if(!w||!h)return null;
    var c=cropWindow(w,h,crop.zoom,crop.cx,crop.cy);
    img.style.width=(100/c.u)+"%";img.style.height=(100/c.v)+"%";
    img.style.left=(50-c.cx*100/c.u)+"%";img.style.top=(50-c.cy*100/c.v)+"%";
    return c;
  }
  function bindCrops(root){
    root.querySelectorAll("img.crop").forEach(function(img){
      var apply=function(){placeCrop(img,{cx:Number(img.dataset.cx),cy:Number(img.dataset.cy),zoom:Number(img.dataset.zoom)});img.classList.add("ready");};
      if(img.complete&&img.naturalWidth)apply();else img.onload=apply;
    });
  }
  function thumbWell(id,interactive){
    var p=batchPreset(id)||{},item=rowThumb(id),inner=p.cover?photoImg(p.cover,{cx:p.coverX,cy:p.coverY,zoom:p.coverZoom}):item?'<span class="thumb-item" data-thumbid="'+esc(item)+'"></span>':icon("i-camera","glyph");
    var kept=p.thumbUpdate!=="always"&&String(p.blueprintId||"").trim();
    var tag=interactive?'button type="button" data-thumb-look="'+esc(id)+'" title="'+esc(T("photoStudio"))+'" aria-label="'+esc(T("photoStudio"))+'"':'span';
    return '<'+tag+' class="thumb-w">'+inner+(kept?'<span class="lock" title="'+esc(T("thKeep"))+'">'+icon("i-lock")+'</span>':'')+'</'+(interactive?'button':'span')+'>';
  }
  async function prepareThumbImage(file){
    if(!file||!/^image\//.test(file.type||""))throw new Error(T("thImageType"));
    var bmp=await createImageBitmap(file),max=2400,s=Math.min(1,max/Math.max(bmp.width,bmp.height));
    var w=Math.max(1,Math.round(bmp.width*s)),h=Math.max(1,Math.round(bmp.height*s)),c=document.createElement("canvas");
    c.width=w;c.height=h;var g=c.getContext("2d");g.fillStyle="#000";g.fillRect(0,0,w,h);g.imageSmoothingQuality="high";g.drawImage(bmp,0,0,w,h);
    if(bmp.close)bmp.close();
    return await new Promise(function(resolve,reject){c.toBlob(function(b){if(b)resolve(b);else reject(new Error(T("thImageType")));},"image/jpeg",0.92);});
  }
  function thumbChanged(){
    return loadBatchState(true).then(function(){paintWearing();if($("uploadDlg").open&&upload.step==="review")paintUpload();});
  }

  /* ---------- Upload avatar (one avatar) ---------- */
  var scene={review:null,job:"",timer:0};
  async function openSceneUpload(){
    var dlg=$("sceneDlg");scene.review=null;
    dlg.innerHTML='<div class="dlg-head"><h2 id="sceneHeading">'+esc(T("uploadAvatar"))+'</h2></div><div class="dlg-body">'+
      '<div class="scene-sum"><div class="thumb-l" id="scThumb">'+esc(LT("preview.unavailable"))+'</div><div><span class="sub" id="scBadge"></span><div class="item-title" id="scName">—</div><label id="scNameWrap" hidden><span class="sub">'+esc(T("avatarName"))+'</span><input id="scNameInput" maxlength="100"></label></div></div>'+
      '<p class="up-msg" id="scMsg" role="status">'+esc(T("checking"))+'</p><div class="bar indet" id="scBar" hidden><div></div></div>'+
      '<label class="consent"><input type="checkbox" id="scConsent"><span><strong>'+esc(T("rights"))+'</strong><span class="sub">'+esc(T("rightsSub"))+'</span></span></label>'+
      '</div><div class="dlg-foot"><button type="button" class="btn" id="scCheck" disabled>'+esc(T("buildCheck"))+'</button><span class="grow"></span><button type="button" class="btn btn-ghost" id="scClose">'+esc(T("close"))+'</button><button type="button" class="btn btn-danger" id="scCancel" hidden>'+esc(T("cancel"))+'</button><button type="button" class="btn btn-primary" id="scGo" disabled>'+esc(T("upload"))+'</button></div>';
    dlg.showModal();
    $("scClose").onclick=function(){dlg.close();};
    $("scConsent").onchange=sceneButtons;
    $("scCheck").onclick=function(){startScene(true);};
    $("scGo").onclick=function(){startScene(false);};
    $("scCancel").onclick=function(){if(scene.job)api("/api/scene_upload_cancel?job="+encodeURIComponent(scene.job)).then(function(r){sceneMsg(r.message);}).catch(function(e){sceneMsg(e.message);});};
    try{
      var r=await api("/api/scene_upload_review");scene.review=r;
      R.text($("scName"),r.name||"—");R.text($("scBadge"),r.isNew?T("newU"):T("updateU"));
      $("scNameWrap").hidden=!r.isNew;$("scNameInput").value=r.name||"";
      if(r.avatarId){var img=new Image();img.alt="";img.onload=function(){$("scThumb").replaceChildren(img);};img.src="/api/scene_upload_thumbnail?avatarId="+r.avatarId;}
      sceneMsg(r.ok?"":r.message,r.ok?"":"warn");sceneButtons();
    }catch(error){sceneMsg(error.message,"warn");}
  }
  function sceneMsg(text,tone){var m=$("scMsg");if(!m)return;m.textContent=text||"";m.className="up-msg"+(tone==="warn"?" warn-t":"");}
  function sceneButtons(){
    if(!$("scGo"))return;var ok=scene.review&&scene.review.ok,busy=!!scene.job;
    $("scCheck").disabled=!ok||busy;$("scGo").disabled=!ok||busy||!$("scConsent").checked;$("scConsent").disabled=busy;
    $("scCancel").hidden=!busy;$("scClose").disabled=busy;$("scBar").hidden=!busy;
  }
  async function startScene(check){
    var r=scene.review;if(!r||!r.ok||scene.job)return;
    if(!check&&!$("scConsent").checked)return;
    scene.job="starting";sceneButtons();sceneMsg(check?T("checking"):T("working"));
    try{
      var res=await api("/api/scene_upload?avatarId="+r.avatarId+"&blueprintId="+encodeURIComponent(r.blueprintId||"")+"&name="+encodeURIComponent($("scNameInput").value)+"&consent="+($("scConsent").checked?1:0)+"&check="+(check?1:0));
      if(!res.ok)throw new Error(res.message||T("failed"));
      scene.job=res.job;pollScene();
    }catch(error){scene.job="";sceneButtons();sceneMsg(error.message,"warn");}
  }
  async function pollScene(){
    try{
      var res=await api("/api/upload_result?job="+encodeURIComponent(scene.job));
      sceneMsg(res.message||(res.pending?T("working"):""),res.pending||res.ok?"":"warn");
      var pct=(res.message||"").match(/(\d+(?:\.\d+)?)%/),bar=$("scBar");
      if(bar){bar.classList.toggle("indet",!pct);bar.firstChild.style.width=pct?Math.min(100,Number(pct[1]))+"%":"";}
      if(res.pending){scene.timer=setTimeout(pollScene,1000);return;}
      scene.job="";scene.review=null;sceneButtons();$("scCheck").disabled=$("scGo").disabled=true;refreshState();
      if(res.ok)toast(res.message,"ok");
    }catch(error){sceneMsg(error.message);scene.timer=setTimeout(pollScene,3000);}
  }
  $("sceneDlg").addEventListener("cancel",function(event){if(scene.job)event.preventDefault();});

  /* ---------- Activity ---------- */
  $("statusBtn").onclick=function(){
    var pop=$("activityPop"),btn=this;if(!pop.hidden){pop.hidden=true;btn.setAttribute("aria-expanded","false");return;}
    var r=btn.getBoundingClientRect();pop.style.top=Math.round(r.bottom+6)+"px";
    pop.hidden=false;btn.setAttribute("aria-expanded","true");paintActivity();
    closeOnOutside(pop,btn,function(){btn.setAttribute("aria-expanded","false");});
  };
  function paintActivity(){
    var s=S||{},pop=$("activityPop");
    // Queued changes first (newest on top), then other notes from this session.
    var events=outbox.filter(function(e){return !e.dismissed;}).slice(-10).reverse().map(function(e){
      var attn=e.state==="failed",ok=e.state==="done";
      return {id:e.id,label:e.label,sub:ok?new Date(e.doneAt).toLocaleTimeString([],{hour:"2-digit",minute:"2-digit"}):entryState(e),kind:attn?"bad":ok?"ok":"",entry:e,attn:attn,cancel:e.state==="waiting"};
    }).concat(activityLog.slice(0,5).map(function(e){return {id:"l"+e.id,label:e.message,sub:e.time,kind:e.type==="err"?"bad":e.type==="ok"?"ok":""};}));
    var pending=0;
    var html='<div class="act-head"><h2 id="activityHeading">'+esc(T("activity"))+'</h2></div>'+
      '<div class="act-sec"><h3>'+esc(T("changes"))+'</h3>'+
        (upload.running?'<div class="ev"><span class="ic">'+spinner()+'</span><span class="ev-copy"><strong>'+esc(T("uploadingN",Math.min((upload.q.index||0)+1,upload.q.total||1),upload.q.total||1))+'</strong><span class="acts"><button type="button" class="btn sm" id="actUpload">'+esc(T("upload"))+'</button></span></span></div>':'')+
        (pending?'<div class="ev"><span class="ic">'+spinner()+'</span><span class="ev-copy"><strong>'+esc(T("pending",pending))+'</strong></span></div>':'')+
        (events.length?events.map(function(e){
          return '<div class="ev"><span class="ic '+e.kind+'">'+(e.kind==="ok"?icon("i-check"):e.kind==="bad"?icon("i-warn"):spinner())+'</span><span class="ev-copy"><strong>'+esc(e.label)+'</strong><span class="sub">'+esc(e.sub)+'</span>'+
            (e.attn?'<span class="acts"><button type="button" class="btn sm" data-retry="'+esc(e.id)+'">'+esc(T("retry"))+'</button><button type="button" class="btn btn-ghost sm" data-dismiss="'+esc(e.id)+'">'+esc(T("dismiss"))+'</button></span>':
             e.cancel?'<span class="acts"><button type="button" class="btn btn-ghost sm" data-cancel="'+esc(e.id)+'">'+esc(T("cancel"))+'</button></span>':'')+'</span></div>';
        }).join(""):(pending||upload.running?'':'<p class="sub">'+esc(T("noChanges"))+'</p>'))+
      '</div>'+
      '<div class="act-sec"><div class="kv"><span class="grow"><strong>'+esc(T("index"))+'</strong><span class="sub">'+esc(s.indexing&&s.total?T("indexing",(s.done||0).toLocaleString(),s.total.toLocaleString()):T("itemsN",(s.outfits||0).toLocaleString()))+'</span></span><button type="button" class="btn sm" id="actIndex"'+(s.indexing||indexAction?" disabled":"")+'>'+esc(T("indexChanges"))+'</button></div>'+
        (s.indexing&&s.total?'<div class="bar"><div style="width:'+Math.round(100*(s.done||0)/Math.max(1,s.total))+'%"></div></div>':'')+
        (s.hiTotal?'<div class="kv"><span class="grow"><strong>'+esc(T("previews"))+'</strong></span><span class="sub">'+esc((s.hiBaked||0).toLocaleString()+" / "+s.hiTotal.toLocaleString())+'</span></div><div class="bar"><div style="width:'+Math.round(100*(s.hiBaked||0)/Math.max(1,s.hiTotal))+'%"></div></div>':'')+
      '</div>'+
      '<div class="act-sec"><div class="kv"><span class="dot '+(!connected?"off":unityBusy?"busy":"")+'"></span><span class="sub">'+esc(!connected?T("offline"):unityBusy?T("unityBusy"):T("connected"))+'</span></div></div>';
    pop.innerHTML=html;
    if($("actUpload"))$("actUpload").onclick=function(){pop.hidden=true;openUpload(null);};
    var idx=$("actIndex");if(idx)idx.onclick=function(){startIndex(this,false);};
    pop.querySelectorAll("[data-retry]").forEach(function(b){b.onclick=function(){retryEntry(Number(b.dataset.retry));};});
    pop.querySelectorAll("[data-dismiss]").forEach(function(b){b.onclick=function(){dismissEntry(Number(b.dataset.dismiss));};});
    pop.querySelectorAll("[data-cancel]").forEach(function(b){b.onclick=function(){cancelEntry(Number(b.dataset.cancel));};});
  }
  function startIndex(button,quiet,full){
    if(indexAction||(S&&S.indexing))return;
    if(button)busyButton(button,true);indexAction=Date.now();
    api(full?"/api/index?full=1":"/api/index").then(function(r){
      if(!r||!r.ok)throw new Error(r&&r.message||LT("index.failed"));
      if(!quiet)toast(r.message,"ok");refreshState();
    }).catch(function(error){toast(error.message||LT("index.failed"),"err");indexAction=false;})
      .finally(function(){if(button)busyButton(button,false);});
  }

  /* ---------- Settings ---------- */
  $("settingsBtn").onclick=openSettings;
  function openSettings(){
    var dlg=$("settingsDlg"),s=S||{},storedLang=stored("wardrobeLang","");
    var bases=[{guid:"",name:T("automatic")}].concat(s.baseAvatars||[]);
    dlg.innerHTML='<div class="dlg-head"><h2 id="settingsHeading">'+esc(T("settings"))+'</h2><button type="button" class="btn btn-ghost icon-btn sm" id="setClose" aria-label="'+esc(T("close"))+'">'+icon("i-x")+'</button></div><div class="dlg-body">'+
      '<section class="set-sec"><h3>'+esc(T("general"))+'</h3>'+
        '<label class="set-row"><span>'+esc(T("language"))+'</span><select id="setLang"><option value="">'+esc(T("auto"))+'</option>'+langList.map(function(l){return '<option value="'+esc(l.code)+'"'+(l.code===storedLang?" selected":"")+'>'+esc(l.name||l.code)+'</option>';}).join("")+'</select></label>'+
        '<div class="set-row"><span>'+esc(T("version"))+' <span class="sub">'+esc(s.wardrobeVersion||"")+'</span></span><a id="wardrobeUpdate" class="btn sm" href="https://gryphprime.github.io/avatar-wardrobe-vpm/#update" target="_blank" rel="noopener noreferrer" hidden></a></div>'+
      '</section>'+
      '<section class="set-sec"><h3>'+esc(T("looks"))+'</h3>'+
        '<label class="set-row"><span>'+esc(T("multipleLooks"))+'</span><input type="checkbox" class="sw" id="setMulti"'+(multi?" checked":"")+'></label>'+
        '<label class="set-row"><span>'+esc(T("baseAvatar"))+'</span><select id="setBase"'+(s.avatarBaseEditable?"":" disabled")+'>'+bases.map(function(b){return '<option value="'+esc(b.guid)+'"'+(b.guid===(s.avatarOverrideGuid||"")?" selected":"")+' title="'+esc(b.path||"")+'">'+esc(b.name)+'</option>';}).join("")+'</select></label>'+
        (multi?'<label class="set-row"><span>'+esc(T("everyUpload"))+'</span><input type="checkbox" class="sw" id="setPhotos" disabled></label>':'')+
      '</section>'+
      '<section class="set-sec"><h3>'+esc(T("tools"))+'</h3>'+
        '<label class="set-row"><span>'+esc(T("menuLayout"))+'</span><input type="checkbox" class="sw" id="setToolMenu"'+(stored("wardrobeV2.tool.menu","0")==="1"?" checked":"")+'></label>'+
        '<label class="set-row"><span>'+esc(T("avatarEditor"))+'</span><input type="checkbox" class="sw" id="setToolEditor"'+(stored("wardrobeV2.tool.editor","0")==="1"?" checked":"")+'></label>'+
      '</section>'+
      '<section class="set-sec"><h3>'+esc(T("maintenance"))+'</h3><div class="btn-row">'+
        '<button type="button" class="btn sm" data-m="index">'+esc(T("indexChanges"))+'</button><button type="button" class="btn sm" data-m="reindex">'+esc(T("reindex"))+'</button>'+
        '<button type="button" class="btn sm" data-m="cache">'+esc(T("clearCache"))+'</button><button type="button" class="btn sm" data-m="toggles">'+esc(T("regenToggles"))+'</button>'+
        '<button type="button" class="btn sm" data-m="migrate">'+esc(T("migrate"))+'</button><button type="button" class="btn sm" data-m="diag">'+esc(T("checkPreviews"))+'</button>'+
      '</div></section>'+
      '<section class="set-sec"><h3>'+esc(T("help"))+'</h3><div class="btn-row"><button type="button" class="btn sm" id="setReport">'+esc(T("reportProblem"))+'</button><a class="btn btn-ghost sm" href="/">'+esc(T("classic"))+'</a></div></section>'+
      '</div>';
    dlg.showModal();
    window.WardrobeUpdates.refresh(s.wardrobeVersion,LT);
    $("setClose").onclick=function(){dlg.close();};
    $("setLang").onchange=function(){R.store("wardrobeLang",this.value);loadLangs().then(function(){applyStrings();openSettings();relocalize();});};
    // For looks without a photo of their own.
    if($("setPhotos")){
      var every=$("setPhotos");
      api("/api/look_thumb?id=default",{method:"GET"}).then(function(d){if(d&&d.ok){every.checked=d.update==="always";every.disabled=false;}}).catch(function(){});
      every.onchange=function(){
        var want=every.checked;every.disabled=true;
        api(want?"/api/look_studio_save?id=default&auto=1":"/api/look_thumb_set?id=default&update=keep").then(function(r){if(!r||!r.ok)throw new Error(r&&r.message||T("failed"));loadBatchState(true);})
          .catch(function(e){every.checked=!want;toast(e.message,"err");}).finally(function(){every.disabled=false;});
      };
    }
    $("setMulti").onchange=function(){
      var box=this,want=box.checked;box.disabled=true;workflowRevision++;
      api("/api/workflow?mode="+(want?"multi-avatar":"one-avatar")).then(function(r){
        if(!r||!r.ok)throw new Error(r&&r.message||T("failed"));
        multi=want;scope=want?scope:"common";installedSignature="";indexWorn();closeItem(true);paintRail();paintWearing();scopeChanged();loadInstalled();refreshState();
      }).catch(function(e){box.checked=!want;toast(e.message,"err");}).finally(function(){box.disabled=false;});
    };
    $("setBase").onchange=function(){
      var sel=this;sel.disabled=true;
      api("/api/avatar_base?guid="+encodeURIComponent(sel.value)).then(function(r){if(!r||!r.ok)throw new Error(r&&r.message||LT("grid.error"));toast(LT(S&&S.avatarSourceGuid?"avatar.base.saved":"avatar.base.sceneSaved"),"ok");detailCache.clear();})
        .catch(function(e){toast(e.message,"err");}).finally(function(){sel.disabled=false;refreshState();});
    };
    $("setToolMenu").onchange=function(){R.store("wardrobeV2.tool.menu",this.checked?"1":"0");if(!this.checked&&currentView==="menu")setView("wardrobe");paintRail();};
    $("setToolEditor").onchange=function(){R.store("wardrobeV2.tool.editor",this.checked?"1":"0");if(!this.checked&&currentView==="editor")setView("wardrobe");paintRail();};
    $("setReport").onclick=function(){window.WardrobeReporting.openBug();};
    dlg.querySelector(".btn-row").onclick=function(event){var b=event.target.closest("[data-m]");if(b)maintenance(b.dataset.m,b);};
  }
  function maintenance(kind,button){
    if(kind==="index"){startIndex(button,false);return;}
    if(kind==="reindex"){if(confirm(LT("index.confirm")))startIndex(button,false,true);return;}
    if(kind==="cache"){
      if(!confirm(LT("cache.confirm")))return;busyButton(button,true);
      api("/api/cache_clear",{timeout:120000}).then(function(r){if(!r||!r.ok)throw new Error(r&&r.message||LT("grid.error"));location.reload();}).catch(function(e){toast(e.message,"err");busyButton(button,false);});
      return;
    }
    var path={toggles:"/api/regenerate_toggles",migrate:"/api/migrate_avatar",diag:"/api/diag"}[kind];
    busyButton(button,true);
    api(path,kind==="diag"?{method:"GET"}:undefined).then(function(r){
      if(!r||r.ok===0||r.ok===false)throw new Error(r&&r.message||T("failed"));
      if(kind==="diag")toast(LT("diag.summary",r.thumbsOnDisk||0,r.hiThumbsOnDisk||0,r.deadCount||0,r.samplePreview?LT("diag.sample.ready"):LT("diag.sample.missing")),"ok");
      else toast(r.message||LT("ui.legacy.presets.migrated"),"ok");
      detailCache.clear();refreshState();
    }).catch(function(e){toast(e.message,"err");}).finally(function(){busyButton(button,false);});
  }
  function relocalize(){
    applyStrings();cardCache.clear();grid.innerHTML="";renderGrid();detailCache.clear();loadShops();loadCatalog(false,true);installedSignature="";loadInstalled();paintRail();paintStatus();paintWearing();
    if(item&&item.d)openItem(item.d.id,item.v&&item.v.guid,item.instance);
    
  }

  /* ---------- Views ---------- */
  var editorTab="objects";
  function setView(view){
    if(view===currentView&&view!=="wardrobe"){return;}
    if(view==="looks"&&!multi)view="wardrobe";
    if(view!=="wardrobe")closeItem(true);
    closeLookPop();
    // On a phone the page itself scrolls; a new section starts at its top.
    if(view!==currentView&&innerWidth<=760)window.scrollTo(0,0);
    currentView=view;document.body.dataset.view=view;
    $("viewWardrobe").hidden=view!=="wardrobe";$("viewLooks").hidden=view!=="looks";$("viewMenu").hidden=view!=="menu";$("viewEditor").hidden=view!=="editor";
    if(view==="looks")loadBatchState();
    if(view==="menu")window.WardrobeMenuOrganizer.configure({api:api,T:LT,root:$("menuOrganizer")}).show();
    if(view==="editor")showEditorTab(editorTab);
    if(view==="wardrobe")setTimeout(function(){previews.resume();maybeMore();},0);
    paintRail();
  }
  function showEditorTab(tab){
    editorTab=tab;
    document.querySelectorAll("[data-etab]").forEach(function(t){var on=t.dataset.etab===tab;t.classList.toggle("on",on);t.setAttribute("aria-selected",String(on));});
    $("advancedScene").hidden=tab!=="objects";$("appearanceEditor").hidden=tab!=="materials";
    if(tab==="objects")window.WardrobeSceneEditor.configure({api:api,T:LT,root:$("advancedScene")}).show();
    else window.WardrobeAppearanceEditor.configure({api:api,T:LT,root:$("appearanceEditor"),scope:function(){return effectiveScope();},onChange:refreshState}).show();
  }
  document.querySelectorAll("[data-etab]").forEach(function(t){t.onclick=function(){showEditorTab(t.dataset.etab);};});

  /* ---------- Keyboard ---------- */
  document.addEventListener("keydown",function(event){
    var typing=event.target.closest("input,textarea,select,[contenteditable=true]");
    if((event.metaKey||event.ctrlKey)&&event.key.toLowerCase()==="k"){event.preventDefault();if(fit)return;setView("wardrobe");$("search").focus();$("search").select();return;}
    if(event.key==="Escape"){
      if(document.querySelector("dialog[open]"))return;
      if(openMenuNode){closeMenu();return;}
      var pops=["filterPop","avatarPop","activityPop","lookPop"].map($).filter(function(p){return !p.hidden;});
      if(!$("lookPop").hidden)setTimeout(function(){$("lookPick").setAttribute("aria-expanded","false");$("lookPick").focus();});
      if(pops.length){pops.forEach(function(p){p.hidden=true;});return;}
      if(fit){closeFit();return;}
      if(item){closeItem();return;}
    }
    // [ and ] walk through the looks from anywhere on the page.
    if((event.key==="["||event.key==="]")&&!typing&&!fit&&!event.metaKey&&!event.ctrlKey&&!event.altKey&&!document.querySelector("dialog[open]")){event.preventDefault();stepLook(event.key==="]"?1:-1);return;}
    if(typing||fit||!item||!item.variants||item.variants.length<2)return;
    if(event.key==="ArrowLeft"||event.key==="ArrowRight"){event.preventDefault();selectVariant((item.i+(event.key==="ArrowRight"?1:-1)+item.variants.length)%item.variants.length);}
  });
  window.addEventListener("beforeunload",function(event){if((fit&&fitDirty())||(item&&item.dirty)){event.preventDefault();event.returnValue="";}});

  /* ---------- Boot ---------- */
  // Item size. The old "Compact cards" switch carries over as a small size.
  (function(){
    var slider=$("cardSize"),min=+slider.min,max=+slider.max;
    var size=parseInt(stored("wardrobeV2.cardSize",stored("wardrobeCompact","0")==="1"?"120":"200"),10);
    function apply(value){
      size=Math.max(min,Math.min(max,value||200));slider.value=size;
      var style=document.documentElement.style;style.setProperty("--card-min",size+"px");style.setProperty("--card-gap",size<150?"14px 10px":"20px 14px");
    }
    apply(size);
    slider.oninput=function(){apply(+slider.value);};
    slider.onchange=function(){R.store("wardrobeV2.cardSize",String(size));maybeMore();};
  })();
  if(!/Mac|iPhone|iPad/.test(navigator.platform||navigator.userAgent)){var kbd=document.querySelector(".search kbd");if(kbd)kbd.textContent="Ctrl K";}
  document.body.dataset.view="wardrobe";
  paintStatus();
  loadLangs().then(function(){
    applyStrings();paintRail();paintWearing();renderGrid();tick();reconnectUpload();
  });
})();
