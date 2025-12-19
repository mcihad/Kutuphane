const d="kutuphane-theme";class m{static currentTheme="light";static init(){const e=localStorage.getItem(d);if(e)this.currentTheme=e;else{const t=window.matchMedia("(prefers-color-scheme: dark)").matches;this.currentTheme=t?"dark":"light"}this.apply(),this.setupToggleButtons(),this.listenSystemChanges()}static toggle(){this.currentTheme=this.currentTheme==="light"?"dark":"light",this.apply(),this.save()}static get(){return this.currentTheme}static set(e){this.currentTheme=e,this.apply(),this.save()}static apply(){const e=document.documentElement;this.currentTheme==="dark"?e.classList.add("dark"):e.classList.remove("dark"),this.updateToggleIcons()}static save(){localStorage.setItem(d,this.currentTheme)}static setupToggleButtons(){document.querySelectorAll("[data-theme-toggle]").forEach(t=>{t.addEventListener("click",()=>{this.toggle()})})}static updateToggleIcons(){document.querySelectorAll("[data-theme-toggle]").forEach(t=>{const s=t.querySelector('[data-theme-icon="sun"]'),i=t.querySelector('[data-theme-icon="moon"]');s&&i&&(this.currentTheme==="dark"?(s.classList.remove("hidden"),i.classList.add("hidden")):(s.classList.add("hidden"),i.classList.remove("hidden")))})}static listenSystemChanges(){window.matchMedia("(prefers-color-scheme: dark)").addEventListener("change",e=>{localStorage.getItem(d)||(this.currentTheme=e.matches?"dark":"light",this.apply())})}}class p{static isOpen=!1;static sidebarElement=null;static overlayElement=null;static init(){this.sidebarElement=document.getElementById("sidebar"),this.overlayElement=document.getElementById("sidebar-overlay"),this.setupMobileToggle(),this.setupMenuItems(),this.setupSearch(),this.setupOverlay(),this.checkScreenSize(),window.addEventListener("resize",()=>this.checkScreenSize())}static toggle(){this.isOpen=!this.isOpen,this.updateSidebarState()}static open(){this.isOpen=!0,this.updateSidebarState()}static close(){this.isOpen=!1,this.updateSidebarState()}static updateSidebarState(){!this.sidebarElement||!this.overlayElement||(this.isOpen?(this.sidebarElement.classList.remove("-translate-x-full"),this.sidebarElement.classList.add("translate-x-0"),this.overlayElement.classList.remove("hidden","opacity-0"),this.overlayElement.classList.add("opacity-100"),document.body.classList.add("overflow-hidden","md:overflow-auto")):(this.sidebarElement.classList.add("-translate-x-full"),this.sidebarElement.classList.remove("translate-x-0"),this.overlayElement.classList.add("opacity-0"),setTimeout(()=>{this.overlayElement?.classList.add("hidden")},200),document.body.classList.remove("overflow-hidden")))}static setupMobileToggle(){document.querySelectorAll("[data-sidebar-toggle]").forEach(t=>{t.addEventListener("click",s=>{s.stopPropagation(),this.toggle()})})}static setupOverlay(){this.overlayElement?.addEventListener("click",()=>{this.close()})}static setupMenuItems(){document.querySelectorAll("[data-menu-toggle]").forEach(t=>{t.addEventListener("click",s=>{s.preventDefault();const i=t.getAttribute("data-menu-toggle");i&&this.toggleMenuItem(i)})})}static toggleMenuItem(e){const t=document.getElementById(e),i=document.querySelector(`[data-menu-toggle="${e}"]`)?.querySelector("[data-menu-arrow]");if(!t)return;!t.classList.contains("hidden")?(t.classList.add("hidden"),i?.classList.remove("rotate-90")):(t.classList.remove("hidden"),i?.classList.add("rotate-90"))}static expandItem(e){const t=document.getElementById(e),i=document.querySelector(`[data-menu-toggle="${e}"]`)?.querySelector("[data-menu-arrow]");t&&(t.classList.remove("hidden"),i?.classList.add("rotate-90"))}static collapseItem(e){const t=document.getElementById(e),i=document.querySelector(`[data-menu-toggle="${e}"]`)?.querySelector("[data-menu-arrow]");t&&(t.classList.add("hidden"),i?.classList.remove("rotate-90"))}static setupSearch(){const e=document.getElementById("sidebar-search");e&&e.addEventListener("input",t=>{const s=t.target.value.toLowerCase().trim();this.filterMenuItems(s)})}static filterMenuItems(e){const t=document.querySelectorAll("[data-menu-item]"),s=document.querySelectorAll("[data-submenu]");if(!e){t.forEach(i=>{i.classList.remove("hidden")}),s.forEach(i=>{i.classList.add("hidden"),document.querySelector(`[data-menu-toggle="${i.id}"]`)?.querySelector("[data-menu-arrow]")?.classList.remove("rotate-90")});return}t.forEach(i=>{const a=i.getAttribute("data-menu-item")?.toLowerCase()||"",n=i;if(a.includes(e)){n.classList.remove("hidden");const r=n.closest("[data-submenu]");r&&(r.classList.remove("hidden"),document.querySelector(`[data-menu-toggle="${r.id}"]`)?.querySelector("[data-menu-arrow]")?.classList.add("rotate-90"))}else n.classList.add("hidden")})}static checkScreenSize(){window.innerWidth<768?this.isOpen||(this.sidebarElement?.classList.add("-translate-x-full"),this.sidebarElement?.classList.remove("translate-x-0")):(this.sidebarElement?.classList.remove("-translate-x-full"),this.sidebarElement?.classList.add("translate-x-0"),this.overlayElement?.classList.add("hidden"),document.body.classList.remove("overflow-hidden"))}}class g{config;container;input;dropdown;selectedContainer;hiddenInputs;selectedOptions=[];searchTimeout=null;isOpen=!1;inputName;highlightedIndex=-1;currentOptions=[];constructor(e){this.config={placeholder:"Ara veya seç...",multiple:!1,allowAdd:!0,minChars:3,debounceMs:250,...e},this.inputName=e.element.dataset.name||"selected",this.init()}init(){this.createUI(),this.bindEvents(),this.loadInitialValues()}createUI(){const e=this.config.element;e.innerHTML="",e.classList.add("dynamic-select","relative"),this.selectedContainer=document.createElement("div"),this.selectedContainer.className="ds-tags flex flex-wrap gap-1.5 mb-2 empty:hidden";const t=document.createElement("div");t.className="relative",this.input=document.createElement("input"),this.input.type="text",this.input.placeholder=this.config.placeholder,this.input.autocomplete="off",this.input.className=`w-full px-4 py-3 pr-20 rounded-xl border border-border bg-bg-secondary 
            text-text-primary placeholder-text-muted focus:outline-none focus:ring-2 
            focus:ring-accent focus:border-transparent transition-all`;const s=document.createElement("div");s.className="absolute right-2 top-1/2 -translate-y-1/2 flex items-center gap-1",s.innerHTML=`
            <button type="button" class="ds-clear p-1.5 text-text-muted hover:text-text-primary rounded-lg hover:bg-bg-tertiary transition-all opacity-0 pointer-events-none" title="Temizle">
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12"/>
                </svg>
            </button>
            ${this.config.allowAdd?`
                <button type="button" class="ds-add p-1.5 text-accent hover:text-accent-hover rounded-lg hover:bg-accent/10 transition-all" title="Yeni Ekle">
                    <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4"/>
                    </svg>
                </button>
            `:""}
            <span class="ds-spinner hidden p-1.5">
                <svg class="w-4 h-4 animate-spin text-text-muted" fill="none" viewBox="0 0 24 24">
                    <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"/>
                    <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z"/>
                </svg>
            </span>
            <span class="ds-chevron p-1.5 text-text-muted transition-transform">
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 9l-7 7-7-7"/>
                </svg>
            </span>
        `,t.appendChild(this.input),t.appendChild(s),this.dropdown=document.createElement("div"),this.dropdown.className=`ds-dropdown absolute z-50 w-full mt-1 bg-bg-primary border border-border 
            rounded-xl shadow-2xl shadow-black/10 max-h-72 overflow-y-auto opacity-0 invisible 
            scale-95 origin-top transition-all duration-150`,this.hiddenInputs=document.createElement("div"),this.hiddenInputs.className="hidden",e.appendChild(this.selectedContainer),e.appendChild(t),e.appendChild(this.dropdown),e.appendChild(this.hiddenInputs)}bindEvents(){this.input.addEventListener("focus",()=>this.open()),this.input.addEventListener("blur",()=>{setTimeout(()=>{this.container?.contains(document.activeElement)||this.close()},150)}),this.input.addEventListener("input",()=>{if(this.searchTimeout&&clearTimeout(this.searchTimeout),this.input.value.trim().length<this.config.minChars){this.showSpinner(!1),this.renderEmpty("");return}this.showSpinner(!0),this.searchTimeout=setTimeout(()=>this.search(),this.config.debounceMs)}),this.input.addEventListener("keydown",e=>this.handleKeyboard(e)),document.addEventListener("click",e=>{this.config.element.contains(e.target)||this.close()}),this.config.element.querySelector(".ds-clear")?.addEventListener("click",e=>{e.stopPropagation(),this.clear(),this.input.focus()}),this.config.element.querySelector(".ds-add")?.addEventListener("click",e=>{e.stopPropagation(),this.openQuickAdd()})}handleKeyboard(e){switch(e.key){case"Escape":this.close();break;case"ArrowDown":e.preventDefault(),this.navigate(1);break;case"ArrowUp":e.preventDefault(),this.navigate(-1);break;case"Enter":e.preventDefault(),this.highlightedIndex>=0&&this.currentOptions[this.highlightedIndex]&&this.select(this.currentOptions[this.highlightedIndex]);break;case"Backspace":!this.input.value&&this.config.multiple&&this.selectedOptions.length>0&&this.remove(this.selectedOptions[this.selectedOptions.length-1]);break}}navigate(e){const t=this.dropdown.querySelectorAll(".ds-option");t.length!==0&&(this.highlightedIndex=Math.max(0,Math.min(t.length-1,this.highlightedIndex+e)),t.forEach((s,i)=>{const a=i===this.highlightedIndex;s.classList.toggle("bg-accent/10",a),s.classList.toggle("text-accent",a)}),t[this.highlightedIndex]?.scrollIntoView({block:"nearest"}))}loadInitialValues(){const e=this.config.element.dataset.initial;if(e)try{const t=JSON.parse(e);(Array.isArray(t)?t:[t]).forEach(i=>this.addToSelection(i,!1))}catch(t){console.warn("DynamicSelect: Invalid initial data",t)}}async search(){const e=this.input.value.trim();try{const t=new URL(this.config.searchUrl,window.location.origin);t.searchParams.set("term",e);const i=await(await fetch(t.toString())).json();i.success&&Array.isArray(i.data)?(this.currentOptions=this.filterSelected(i.data),this.renderOptions()):(this.currentOptions=[],this.renderEmpty(e))}catch(t){console.error("DynamicSelect: Search failed",t),this.renderError()}finally{this.showSpinner(!1)}}filterSelected(e){const t=new Set(this.selectedOptions.map(s=>String(s.id)));return e.filter(s=>!t.has(String(s.id)))}renderOptions(){if(this.currentOptions.length===0){this.renderEmpty(this.input.value);return}this.highlightedIndex=0,this.dropdown.innerHTML=this.currentOptions.map((e,t)=>`
            <div class="ds-option flex items-center gap-3 px-4 py-2.5 cursor-pointer transition-colors
                hover:bg-accent/10 ${t===0?"bg-accent/5":""}"
                data-index="${t}">
                <span class="flex-1 truncate">${this.escapeHtml(e.text)}</span>
                ${e.extra?`<span class="text-xs text-text-muted">${this.escapeHtml(e.extra)}</span>`:""}
            </div>
        `).join(""),this.dropdown.querySelectorAll(".ds-option").forEach(e=>{e.addEventListener("click",()=>{const t=parseInt(e.getAttribute("data-index"));this.select(this.currentOptions[t])}),e.addEventListener("mouseenter",()=>{this.dropdown.querySelectorAll(".ds-option").forEach(t=>{t.classList.remove("bg-accent/10","text-accent")}),e.classList.add("bg-accent/10"),this.highlightedIndex=parseInt(e.getAttribute("data-index"))})}),this.open()}renderEmpty(e){const t=this.config.allowAdd&&e.length>0;this.dropdown.innerHTML=`
            <div class="px-4 py-8 text-center">
                <div class="text-text-muted mb-2">
                    ${e?`<span class="font-medium">"${this.escapeHtml(e)}"</span> bulunamadı`:"Aramak için yazın..."}
                </div>
                ${t?`
                    <button type="button" class="ds-quick-add-inline mt-2 px-4 py-2 bg-accent text-white 
                        text-sm font-medium rounded-lg hover:bg-accent-hover transition-colors">
                        + Yeni Ekle
                    </button>
                `:""}
            </div>
        `,this.dropdown.querySelector(".ds-quick-add-inline")?.addEventListener("click",()=>{this.openQuickAdd()})}renderError(){this.dropdown.innerHTML=`
            <div class="px-4 py-8 text-center text-red-500">
                Arama sırasında bir hata oluştu
            </div>
        `}select(e){this.addToSelection(e,!0),this.config.multiple?(this.input.value="",this.search()):(this.input.value=e.text,this.close())}addToSelection(e,t){this.selectedOptions.find(s=>String(s.id)===String(e.id))||(this.config.multiple||(this.selectedOptions=[]),this.selectedOptions.push(e),this.updateUI(),t&&this.config.onSelect&&this.config.onSelect(e))}remove(e){this.selectedOptions=this.selectedOptions.filter(t=>String(t.id)!==String(e.id)),this.updateUI(),this.config.onRemove&&this.config.onRemove(e),!this.config.multiple&&this.selectedOptions.length===0&&(this.input.value="")}updateUI(){this.config.multiple&&(this.selectedContainer.innerHTML=this.selectedOptions.map(t=>`
                <span class="ds-tag inline-flex items-center gap-1.5 px-2.5 py-1 bg-accent/10 
                    text-accent text-sm font-medium rounded-lg" data-id="${t.id}">
                    ${this.escapeHtml(t.text)}
                    <button type="button" class="ds-tag-remove hover:text-accent-hover">
                        <svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12"/>
                        </svg>
                    </button>
                </span>
            `).join(""),this.selectedContainer.querySelectorAll(".ds-tag-remove").forEach(t=>{t.addEventListener("click",s=>{s.stopPropagation();const i=t.closest(".ds-tag").dataset.id,a=this.selectedOptions.find(n=>String(n.id)===i);a&&this.remove(a)})})),this.hiddenInputs.innerHTML=this.selectedOptions.map(t=>`<input type="hidden" name="${this.inputName}" value="${t.id}" />`).join("");const e=this.config.element.querySelector(".ds-clear");if(e){const t=this.selectedOptions.length>0||this.input.value.length>0;e.classList.toggle("opacity-0",!t),e.classList.toggle("pointer-events-none",!t)}}clear(){this.selectedOptions=[],this.input.value="",this.updateUI()}open(){if(this.isOpen)return;this.isOpen=!0,this.dropdown.classList.remove("opacity-0","invisible","scale-95"),this.dropdown.classList.add("opacity-100","visible","scale-100"),this.config.element.querySelector(".ds-chevron")?.classList.add("rotate-180"),(this.dropdown.innerHTML===""||!this.dropdown.querySelector(".ds-option"))&&this.search()}close(){if(!this.isOpen)return;this.isOpen=!1,this.dropdown.classList.add("opacity-0","invisible","scale-95"),this.dropdown.classList.remove("opacity-100","visible","scale-100"),this.config.element.querySelector(".ds-chevron")?.classList.remove("rotate-180")}showSpinner(e){this.config.element.querySelector(".ds-spinner")?.classList.toggle("hidden",!e)}openQuickAdd(){if(!this.config.quickAddUrl)return;const e=this.getOrCreateModal(),t=this.detectType(),s=this.input.value.trim();e.querySelector(".qa-title").textContent=this.getModalTitle(t),e.querySelector(".qa-content").innerHTML=this.getModalForm(t,s),e.querySelector(".qa-save")?.addEventListener("click",()=>this.saveQuickAdd(t,e)),e.querySelector(".qa-cancel")?.addEventListener("click",()=>this.closeModal(e)),e.querySelector(".qa-overlay")?.addEventListener("click",()=>this.closeModal(e)),e.classList.remove("hidden"),setTimeout(()=>{e.querySelector("input")?.focus()},100)}getOrCreateModal(){let e=document.getElementById("ds-quick-add-modal");return e||(e=document.createElement("div"),e.id="ds-quick-add-modal",e.className="fixed inset-0 z-[100] hidden",e.innerHTML=`
                <div class="qa-overlay absolute inset-0 bg-black/50 backdrop-blur-sm"></div>
                <div class="absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 
                    bg-bg-primary rounded-2xl shadow-2xl w-full max-w-md p-6 border border-border">
                    <h3 class="qa-title text-lg font-semibold text-text-primary mb-4"></h3>
                    <div class="qa-content"></div>
                </div>
            `,document.body.appendChild(e)),e}detectType(){const e=this.config.quickAddUrl||"";return e.includes("Author")?"author":e.includes("Category")?"category":e.includes("Publisher")?"publisher":e.includes("Language")?"language":"generic"}getModalTitle(e){const t={author:"Yeni Yazar Ekle",category:"Yeni Kategori Ekle",publisher:"Yeni Yayınevi Ekle",language:"Yeni Dil Ekle",generic:"Yeni Ekle"};return t[e]||t.generic}getModalForm(e,t){const s=this.escapeHtml(t),i="w-full px-4 py-2.5 rounded-xl border border-border bg-bg-secondary text-text-primary focus:ring-2 focus:ring-accent focus:border-transparent",a="flex-1 px-4 py-2.5 rounded-xl font-medium transition-colors",n={author:`
                <div class="grid grid-cols-2 gap-3 mb-4">
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Ad *</label>
                        <input type="text" class="qa-field ${i}" data-field="firstName" value="${s}" />
                    </div>
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Soyad</label>
                        <input type="text" class="qa-field ${i}" data-field="lastName" />
                    </div>
                </div>
            `,category:`
                <div class="space-y-4 mb-4">
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Kategori Adı *</label>
                        <input type="text" class="qa-field ${i}" data-field="name" value="${s}" />
                    </div>
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Kod (DDC/UDC)</label>
                        <input type="text" class="qa-field ${i}" data-field="code" placeholder="Örn: 800" />
                    </div>
                </div>
            `,publisher:`
                <div class="mb-4">
                    <label class="block text-sm font-medium text-text-primary mb-1.5">Yayınevi Adı *</label>
                    <input type="text" class="qa-field ${i}" data-field="name" value="${s}" />
                </div>
            `,language:`
                <div class="space-y-4 mb-4">
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Dil Adı *</label>
                        <input type="text" class="qa-field ${i}" data-field="name" value="${s}" />
                    </div>
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Dil Kodu * (ISO)</label>
                        <input type="text" class="qa-field ${i}" data-field="code" placeholder="tr, en, de..." maxlength="10" />
                    </div>
                </div>
            `,generic:`
                <div class="mb-4">
                    <label class="block text-sm font-medium text-text-primary mb-1.5">Ad *</label>
                    <input type="text" class="qa-field ${i}" data-field="name" value="${s}" />
                </div>
            `};return`
            <div class="qa-error text-red-500 text-sm mb-3 hidden"></div>
            ${n[e]||n.generic}
            <div class="flex gap-3">
                <button type="button" class="qa-cancel ${a} bg-bg-secondary text-text-secondary hover:bg-bg-tertiary">İptal</button>
                <button type="button" class="qa-save ${a} bg-accent text-white hover:bg-accent-hover">Kaydet</button>
            </div>
        `}async saveQuickAdd(e,t){const s={};t.querySelectorAll(".qa-field").forEach(n=>{s[n.dataset.field]=n.value.trim()});const a=t.querySelector(".qa-error");if(e==="author"&&!s.firstName){a.textContent="Ad zorunludur",a.classList.remove("hidden");return}if(e==="language"&&(!s.name||!s.code)){a.textContent="Dil adı ve kodu zorunludur",a.classList.remove("hidden");return}if((e==="category"||e==="publisher")&&!s.name){a.textContent="Ad zorunludur",a.classList.remove("hidden");return}try{const r=await(await fetch(this.config.quickAddUrl,{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify(s)})).json();r.success&&r.data?(this.select({id:r.data.id,text:r.data.text}),this.closeModal(t)):(a.textContent=r.message||"Kayıt başarısız",a.classList.remove("hidden"))}catch{a.textContent="Bir hata oluştu",a.classList.remove("hidden")}}closeModal(e){e.classList.add("hidden")}escapeHtml(e){const t=document.createElement("p");return t.textContent=e||"",t.innerHTML}getSelectedValues(){return[...this.selectedOptions]}setValue(e){this.config.multiple||this.clear(),this.addToSelection(e,!0),this.config.multiple||(this.input.value=e.text)}setValues(e){this.clear(),e.forEach(t=>this.addToSelection(t,!1))}}function u(){document.querySelectorAll("[data-dynamic-select]").forEach(o=>{new g({element:o,searchUrl:o.dataset.searchUrl||"",quickAddUrl:o.dataset.quickAddUrl,placeholder:o.dataset.placeholder,multiple:o.hasAttribute("data-multiple"),allowAdd:o.hasAttribute("data-allow-add"),minChars:parseInt(o.dataset.minChars||"3")})})}const v=["Yazar","Editör","Derleyen","Önsöz Yazarı","Çevirmen"];class f{config;container;addButton;authors=[];inputName;roles;constructor(e){this.config={searchUrl:"/Author/GetSelectList",quickAddUrl:"/Author/QuickCreate",inputName:"Authors",roles:v,...e},this.container=document.getElementById(e.containerId),this.addButton=document.getElementById(e.addButtonId),this.inputName=this.config.inputName,this.roles=this.config.roles,this.init()}init(){this.addButton?.addEventListener("click",()=>this.openSearchModal()),this.loadInitialData()}loadInitialData(){const e=this.container?.dataset.initial;if(e)try{this.authors=JSON.parse(e)}catch{console.warn("AuthorListManager: Invalid initial data")}this.render()}openSearchModal(){const e=this.getOrCreateModal();this.resetModalContent(e),e.classList.remove("hidden"),setTimeout(()=>{e.querySelector("#alm-search-input")?.focus()},100)}getOrCreateModal(){let e=document.getElementById("alm-modal");return e||(e=document.createElement("div"),e.id="alm-modal",e.className="fixed inset-0 z-[100] hidden",e.innerHTML=`
                <div class="alm-overlay absolute inset-0 bg-black/50 backdrop-blur-sm"></div>
                <div class="absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 
                    bg-bg-primary rounded-2xl shadow-2xl w-full max-w-lg max-h-[80vh] 
                    overflow-hidden flex flex-col border border-border">
                    <div class="alm-header p-4 border-b border-border">
                        <h3 class="text-lg font-semibold text-text-primary">Yazar Seç veya Ekle</h3>
                    </div>
                    <div class="alm-search p-4 border-b border-border">
                        <div class="relative">
                            <svg class="absolute left-3 top-1/2 -translate-y-1/2 w-5 h-5 text-text-muted" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z"/>
                            </svg>
                            <input type="text" id="alm-search-input" placeholder="Yazar ara..."
                                class="w-full pl-10 pr-4 py-2.5 rounded-xl border border-border bg-bg-secondary 
                                    text-text-primary placeholder-text-muted focus:ring-2 focus:ring-accent focus:border-transparent" />
                        </div>
                    </div>
                    <div id="alm-results" class="alm-results flex-1 overflow-y-auto p-2 min-h-[200px]">
                        <div class="text-center text-text-muted py-8">Aramak için yazın...</div>
                    </div>
                    <div class="alm-footer p-4 border-t border-border">
                        <button type="button" id="alm-new-btn" class="w-full px-4 py-2.5 bg-accent text-white 
                            rounded-xl font-medium hover:bg-accent-hover transition-colors flex items-center justify-center gap-2">
                            <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4"/>
                            </svg>
                            Yeni Yazar Oluştur
                        </button>
                    </div>
                </div>
            `,document.body.appendChild(e)),e}resetModalContent(e){const t=e.querySelector("#alm-search-input");t&&(t.value="");const s=e.querySelector("#alm-results");s.innerHTML='<div class="text-center text-text-muted py-8">Aramak için yazın...</div>',e.querySelector(".alm-overlay")?.addEventListener("click",()=>this.closeModal());let i;t?.addEventListener("input",()=>{clearTimeout(i),i=setTimeout(()=>this.searchAuthors(t.value),300)}),e.querySelector("#alm-new-btn")?.addEventListener("click",()=>{this.showNewAuthorForm(e,t?.value||"")})}async searchAuthors(e){const t=document.getElementById("alm-results");if(e.length<3){t.innerHTML='<div class="text-center text-text-muted py-8">Aramak için yazın... (en az 3 karakter)</div>';return}t.innerHTML=`
            <div class="text-center text-text-muted py-8">
                <svg class="w-6 h-6 animate-spin mx-auto mb-2" fill="none" viewBox="0 0 24 24">
                    <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"/>
                    <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z"/>
                </svg>
                Aranıyor...
            </div>
        `;try{const i=await(await fetch(`${this.config.searchUrl}?term=${encodeURIComponent(e)}`)).json();if(i.success&&i.data?.length>0){const a=new Set(this.authors.map(r=>r.id)),n=i.data.filter(r=>!a.has(r.id));if(n.length===0){t.innerHTML='<div class="text-center text-text-muted py-8">Tüm sonuçlar zaten ekli</div>';return}t.innerHTML=n.map(r=>`
                    <div class="alm-author-result flex items-center gap-3 p-3 rounded-xl hover:bg-bg-secondary 
                        cursor-pointer transition-colors" data-id="${r.id}" data-text="${this.escapeHtml(r.text)}">
                        <div class="w-8 h-8 rounded-full bg-accent/20 text-accent
                            flex items-center justify-center font-semibold text-sm">
                            ${r.text.charAt(0).toUpperCase()}
                        </div>
                        <div class="flex-1 min-w-0">
                            <div class="font-medium text-text-primary truncate">${this.escapeHtml(r.text)}</div>
                        </div>
                        <svg class="w-5 h-5 text-accent flex-shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4"/>
                        </svg>
                    </div>
                `).join(""),t.querySelectorAll(".alm-author-result").forEach(r=>{r.addEventListener("click",()=>{const l=parseInt(r.getAttribute("data-id")),c=r.getAttribute("data-text");this.addAuthor(l,c),this.closeModal()})})}else t.innerHTML=`
                    <div class="text-center text-text-muted py-8">
                        <span class="font-medium">"${this.escapeHtml(e)}"</span> bulunamadı
                    </div>
                `}catch{t.innerHTML='<div class="text-center text-red-500 py-8">Arama hatası</div>'}}showNewAuthorForm(e,t){const s=e.querySelector(".absolute:last-child");s.innerHTML=`
            <div class="p-4 border-b border-border">
                <h3 class="text-lg font-semibold text-text-primary">Yeni Yazar Ekle</h3>
            </div>
            <div class="p-4 space-y-4">
                <div id="alm-new-error" class="text-red-500 text-sm hidden"></div>
                <div class="grid grid-cols-2 gap-3">
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Ad *</label>
                        <input type="text" id="alm-new-firstname" value="${this.escapeHtml(t)}"
                            class="w-full px-4 py-2.5 rounded-xl border border-border bg-bg-secondary 
                                text-text-primary focus:ring-2 focus:ring-accent focus:border-transparent" />
                    </div>
                    <div>
                        <label class="block text-sm font-medium text-text-primary mb-1.5">Soyad</label>
                        <input type="text" id="alm-new-lastname"
                            class="w-full px-4 py-2.5 rounded-xl border border-border bg-bg-secondary 
                                text-text-primary focus:ring-2 focus:ring-accent focus:border-transparent" />
                    </div>
                </div>
                <div class="flex gap-3 pt-2">
                    <button type="button" id="alm-new-cancel" class="flex-1 px-4 py-2.5 rounded-xl font-medium 
                        bg-bg-secondary text-text-secondary hover:bg-bg-tertiary transition-colors">
                        İptal
                    </button>
                    <button type="button" id="alm-new-save" class="flex-1 px-4 py-2.5 rounded-xl font-medium 
                        bg-accent text-white hover:bg-accent-hover transition-colors">
                        Kaydet
                    </button>
                </div>
            </div>
        `,e.querySelector("#alm-new-cancel")?.addEventListener("click",()=>{this.closeModal()}),e.querySelector("#alm-new-save")?.addEventListener("click",async()=>{const i=document.getElementById("alm-new-firstname").value.trim(),a=document.getElementById("alm-new-lastname").value.trim(),n=document.getElementById("alm-new-error");if(!i){n.textContent="Ad zorunludur",n.classList.remove("hidden");return}try{const l=await(await fetch(this.config.quickAddUrl,{method:"POST",headers:{"Content-Type":"application/json"},body:JSON.stringify({firstName:i,lastName:a})})).json();l.success&&l.data?(this.addAuthor(l.data.id,l.data.text),this.closeModal()):(n.textContent=l.message||"Kayıt başarısız",n.classList.remove("hidden"))}catch{n.textContent="Bir hata oluştu",n.classList.remove("hidden")}}),setTimeout(()=>{document.getElementById("alm-new-firstname")?.focus()},100)}addAuthor(e,t,s="Yazar"){this.authors.find(i=>i.id===e)||(this.authors.push({id:e,name:t,role:s,order:this.authors.length}),this.render())}removeAuthor(e){this.authors.splice(e,1),this.authors.forEach((t,s)=>t.order=s),this.render()}updateRole(e,t){this.authors[e].role=t}render(){if(this.container){if(this.authors.length===0){this.container.innerHTML=`
                <div class="text-center py-8 text-text-muted">
                    <svg class="w-12 h-12 mx-auto mb-3 opacity-50" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" 
                            d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0zm6 3a2 2 0 11-4 0 2 2 0 014 0zM7 10a2 2 0 11-4 0 2 2 0 014 0z"/>
                    </svg>
                    <p class="font-medium">Henüz yazar eklenmedi</p>
                    <p class="text-sm mt-1">Yukarıdaki butona tıklayarak yazar ekleyebilirsiniz</p>
                </div>
            `;return}this.container.innerHTML=this.authors.map((e,t)=>`
            <div class="alm-item flex items-center gap-3 p-3 bg-bg-secondary rounded-xl mb-2 group" data-index="${t}">
                <span class="cursor-move text-text-muted opacity-50 group-hover:opacity-100 transition-opacity">
                    <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 8h16M4 16h16"/>
                    </svg>
                </span>
                <div class="w-8 h-8 rounded-full bg-accent/20 text-accent
                    flex items-center justify-center font-semibold text-sm flex-shrink-0">
                    ${(e.name||"A").charAt(0).toUpperCase()}
                </div>
                <div class="flex-1 min-w-0">
                    <span class="font-medium text-text-primary">${this.escapeHtml(e.name||"İsimsiz Yazar")}</span>
                    <input type="hidden" name="${this.inputName}[${t}].AuthorId" value="${e.id}" />
                    <input type="hidden" name="${this.inputName}[${t}].Order" value="${t}" />
                </div>
                <select name="${this.inputName}[${t}].Role" 
                    class="px-3 py-1.5 rounded-lg border border-border bg-bg-primary text-text-primary 
                        text-sm focus:ring-2 focus:ring-accent focus:border-transparent">
                    ${this.roles.map(s=>`<option value="${s}" ${e.role===s?"selected":""}>${s}</option>`).join("")}
                </select>
                <button type="button" class="alm-remove p-2 text-red-500/70 hover:text-red-500 
                    hover:bg-red-500/10 rounded-lg transition-colors" data-index="${t}">
                    <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" 
                            d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16"/>
                    </svg>
                </button>
            </div>
        `).join(""),this.container.querySelectorAll(".alm-remove").forEach(e=>{e.addEventListener("click",()=>{const t=parseInt(e.getAttribute("data-index"));this.removeAuthor(t)})}),this.container.querySelectorAll("select").forEach((e,t)=>{e.addEventListener("change",()=>this.updateRole(t,e.value))})}}closeModal(){document.getElementById("alm-modal")?.classList.add("hidden")}escapeHtml(e){const t=document.createElement("p");return t.textContent=e||"",t.innerHTML}getAuthors(){return[...this.authors]}setAuthors(e){this.authors=e,this.render()}}function h(){document.querySelectorAll("[data-author-list]").forEach(o=>{const e=o.dataset.addButton;e&&new f({containerId:o.id,addButtonId:e})})}class b{form=null;constructor(e={}){this.form=document.getElementById(e.formId||"bookForm"),this.form&&this.init()}init(){u(),h(),this.initCategorySelect(),this.initTabs(),this.form?.addEventListener("submit",e=>this.handleSubmit(e))}initCategorySelect(){const e=document.getElementById("categoriesContainer");e&&e.querySelectorAll(".category-checkbox").forEach(t=>{t.addEventListener("change",()=>{const s=t.closest(".category-item"),i=s?.querySelector(".primary-star"),a=t.checked;if(i&&i.classList.toggle("hidden",!a),s?.classList.toggle("border-accent",a),s?.classList.toggle("bg-accent/5",a),!a){const n=s?.querySelector(".primary-radio");n?.checked&&(n.checked=!1)}})})}initTabs(){const e=document.querySelectorAll(".book-tab-btn"),t=document.querySelectorAll(".book-tab-content");e.forEach(i=>{i.addEventListener("click",()=>{const a=i.getAttribute("data-tab");e.forEach(n=>{n.classList.toggle("active",n===i),n.classList.toggle("border-accent",n===i),n.classList.toggle("text-accent",n===i),n.classList.toggle("border-transparent",n!==i),n.classList.toggle("text-text-muted",n!==i)}),t.forEach(n=>{n.classList.toggle("hidden",n.id!==`tab-${a}`)})})}),e[0]?.click()}handleSubmit(e){const t=this.form?.querySelectorAll("[required]");let s=!0;t?.forEach(i=>{const a=i;if(a.value.trim())a.classList.remove("ring-2","ring-red-500"),a.parentElement?.querySelector(".field-error")?.remove();else{s=!1,a.classList.add("ring-2","ring-red-500");let n=a.parentElement?.querySelector(".field-error");n||(n=document.createElement("p"),n.className="field-error text-red-500 text-sm mt-1",a.parentElement?.appendChild(n)),n.textContent="Bu alan zorunludur"}}),s||(e.preventDefault(),this.form?.querySelector(".ring-red-500")?.scrollIntoView({behavior:"smooth",block:"center"}))}}function y(){document.getElementById("bookForm")&&new b}document.addEventListener("DOMContentLoaded",()=>{m.init(),p.init(),u(),h(),y(),console.log("Kütüphane Otomasyonu initialized")});
