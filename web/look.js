const LOOKS = ["原样", "黑白漫画", "老赛璐璐", "原画稿", "PC-98", "Game Boy", "孔版", "默片", "N64", "石化"];
const ROWS = { "PC-98": 232, "Game Boy": 144 };
const N64R = 78;
const FS = `varying vec2 v;uniform sampler2D C,D,M;uniform vec2 px;uniform float mode,paper,seed,burst,cell,k;
float h1(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
float vn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h1(i),h1(i+vec2(1,0)),f.x),mix(h1(i+vec2(0,1)),h1(i+1.),f.x),f.y);}
float lum(vec3 c){return dot(c,vec3(.299,.587,.114));}
float bayer(vec2 p){p=floor(mod(p,4.));float x=p.x,y=p.y;vec2 a=mod(vec2(x,y),2.),b=floor(vec2(x,y)/2.);
  float m0=mod(a.x*2.+a.y*3.-4.*a.x*a.y+4.,4.),m1=mod(b.x*2.+b.y*3.-4.*b.x*b.y+4.,4.);return (m0*4.+m1+.5)/16.;}

float dots(vec2 p,float g,float an,float d){float s=sin(an),c=cos(an);vec2 q=mat2(c,-s,s,c)*p*6.28318/g;float t=(cos(q.x)+cos(q.y))*.25+.5;float w=1.6/g;return d<=.004?0.:d>=.996?1.:smoothstep(1.-d-w,1.-d+w,t);}
vec4 col(vec2 u){vec4 c=texture2D(C,u);return vec4(c.a>.5?c.rgb/c.a:vec3(1.),c.a);}   
float body(vec2 u){return smoothstep(.45,.75,texture2D(C,u).a);}
float ground(vec2 u){float a=texture2D(C,u).a;return a<.45?smoothstep(.02,.12,a):0.;}
void main(){vec2 u=v,p=v*px;float H=px.y;vec3 o=vec3(1.),bg=vec3(1.);float A=1.;
if(mode<1.5){ 
  vec4 d=texture2D(D,u);float a=body(u),L=d.r/max(d.a,.001),lit=d.g,ln=d.b,g=H/118.;
  float t=smoothstep(.86,.42,L)*.40;t=t<.05?0.:t;t+=(1.-lit)*(L>.8?.17:.24);if(L<.36)t=1.;
  float ink=max(dots(p,g,.785,t),smoothstep(.3,.6,ln));
  if(L<.36&&lit>.5&&ln<.3)ink=1.;
  vec2 q=p-px*vec2(.5,.52);float r=length(q/px.y),an=atan(q.y,q.x),n=floor(an*38.2),w=h1(vec2(n,seed)),e=abs(fract(an*38.2)-.5);
  float sp=burst*step(.35,w)*smoothstep(.02,-.02,e-(r-.40-.16*h1(vec2(n,seed+3.)))*.9);           
  float gs=dots(p,g,.785,ground(u)*.34);
  o=mix(vec3(1.-max(gs*(1.-burst),sp)),vec3(1.-ink),a);A=max(a,max(gs*step(.5,gs),0.));if(paper<.5&&a<.5)o=vec3(.1);
  o=mix(vec3(.075,.07,.08),vec3(1.,.995,.985),o.r);
}else if(mode<2.5){ 
  vec2 wv=vec2(h1(vec2(seed,1.)),h1(vec2(seed,2.)))-.5;u+=wv*vec2(1.6,2.2)*k/px;
  vec2 wb=vec2(vn(p/(26.*k)+seed*7.),vn(p/(26.*k)+seed*7.+40.))-.5;vec2 uu=u+wb*1.5*k/px;
  vec4 c=col(uu);float a=body(uu);vec3 gl=vec3(0.);for(int i=0;i<12;i++){float t=float(i)*.5236;vec2 q=vec2(cos(t),sin(t))*(i-i/2*2==0?5.:11.)*k/px;vec4 s=texture2D(C,uu+q);gl+=max(s.rgb-.62*s.a,0.)/12.;}
  vec3 m=c.rgb;m=mix(vec3(lum(m)),m,.80);m=pow(m,vec3(1.08))*vec3(.97,.925,.80)+vec3(.055,.045,.06);
  float sh=max(body(u+vec2(-5.,6.)*k/px),max(body(u+vec2(-3.,3.)*k/px),.0))*.30;sh=max(sh,ground(u)*.35);
  float wc=vn(p/(90.*k))*.6+vn(p/(31.*k))*.28+vn(p/(9.*k))*.12;bg=mix(vec3(.66,.73,.68),vec3(.86,.83,.70),smoothstep(.15,.95,wc*.55+v.y*.55));bg*=1.-.05*vn(p/(2.2*k));
  o=mix(bg*(1.-sh),m,a);A=max(a,sh);if(paper<.5&&a<.5)o=mix(vec3(.12,.09,.08),m,a/max(A,.001));
  o+=gl*.55*vec3(1.,.86,.66)*max(a,paper);o+=(h1(p/k+seed*13.)-.5)*.055;
  float du=vn(p/(3.*k)+seed*31.);if(paper>.5&&du>.965)o*=.72;if(paper>.5)o*=1.-.28*pow(length(v-.5)*1.25,3.);
}else if(mode<3.5){ 
  vec2 wb=vec2(vn(p/(18.*k)+seed*9.),vn(p/(18.*k)+seed*9.+40.))-.5;vec2 uu=u+wb*1.7*k/px,e=1.3*k/px;vec4 d=texture2D(D,uu);float a=body(uu),L=d.r/max(d.a,.001);
  vec4 x1=texture2D(D,uu+vec2(e.x,0.)),x2=texture2D(D,uu-vec2(e.x,0.)),y1=texture2D(D,uu+vec2(0.,e.y)),y2=texture2D(D,uu-vec2(0.,e.y));
  float gr=.55+.6*vn(p/(1.5*k)),clean=1.-smoothstep(.05,.3,max(max(x1.b,x2.b),max(max(y1.b,y2.b),d.b)));
  float eg=(abs(x1.g-x2.g)+abs(y1.g-y2.g))*clean,er=(abs(x1.r-x2.r)+abs(y1.r-y2.r))*clean*(1.-smoothstep(.1,.4,eg));
  float ln=smoothstep(.15,.7,d.b),ht=smoothstep(.25,-.05,abs(fract((p.x*.8+p.y*.6)/(5.2*k)+vn(p/(20.*k))*.25)-.5)-.16);
  bg=vec3(.975,.962,.925)-.02*vn(p/(3.*k));o=bg;
  float dk=smoothstep(.34,.20,L)*(1.-ln);                                          
  o=mix(o,vec3(.42,.60,.86),a*(1.-d.g)*clean*(.20+.26*ht*gr));
  o=mix(o,vec3(.27,.25,.28),a*dk*(.35+.45*ht)*gr);
  o=mix(o,vec3(.22,.42,.80),a*smoothstep(.25,.9,eg)*gr*.95);float hv=smoothstep(.16,.30,er);o=mix(o,mix(vec3(.88,.30,.24),vec3(.18,.165,.18),hv),a*smoothstep(.05,.20,er)*min(1.,gr*1.1));
  o=mix(o,vec3(.18,.165,.18),ln*min(1.,gr*1.05));
  float gg=ground(u);o=mix(o,vec3(.42,.60,.86),gg*ht*.30);A=max(a,max(ln,gg*ht*.4));
  if(paper>.5){vec2 q=(p-vec2(px.x*.5,H*.972))/k;float ho=min(length(q)-9.,min(length(max(abs(abs(q)-vec2(100.,0.))-vec2(13.,0.),0.))-6.,1e3));o=mix(o,vec3(.62,.60,.57),smoothstep(1.,-1.,ho));o=mix(o,vec3(.40,.38,.36),smoothstep(1.4,.2,abs(ho)));} 
}else if(mode<5.5){ 
  vec2 n=floor(p/cell);u=(n+.5)*cell/px;vec4 c=col(u);float a=step(.5,texture2D(C,u).a),gr=step(.02,ground(u)),by=bayer(n);vec3 m=c.rgb;
  if(mode<4.5){vec3 P[16];P[0]=vec3(.07,.07,.13);P[1]=vec3(1.);P[2]=vec3(1.,.87,.80);P[3]=vec3(.93,.60,.53);P[4]=vec3(1.,.73,.53);P[5]=vec3(.87,.47,.33);P[6]=vec3(.60,.27,.27);P[7]=vec3(.33,.13,.20);
    P[8]=vec3(.87,.20,.20);P[9]=vec3(.93,.67,.20);P[10]=vec3(.27,.47,.40);P[11]=vec3(.13,.27,.33);P[12]=vec3(.53,.60,.73);P[13]=vec3(.33,.33,.53);P[14]=vec3(.80,.80,.87);P[15]=vec3(.73,.53,.67);
    float ck=mod(n.x+n.y,2.);vec3 sky=mix(vec3(.33,.33,.53),vec3(.86,.62,.72),clamp(1.15-v.y*1.1,0.,1.));m=a>.5?m:sky*(1.-.35*gr);vec3 w=m+(by-.5)*(a>.5?.13:.30);float bd=9.;for(int i=0;i<16;i++){vec3 q=w-P[i];float e=dot(q*q,vec3(.30,.55,.15));if(e<bd){bd=e;o=P[i];}}
    if(paper>.5)o*=.93+.07*step(.34,fract(p.y/cell));A=max(a,gr*ck);if(paper<.5&&a<.5)o=P[0];
  }else{float L=a>.5?lum(m):1.;L=clamp((L-.16)/.70,0.,1.);if(gr>.5&&a<.5)L=.62;float q=floor(L*3.+by);o=q<.5?vec3(.06,.22,.06):q<1.5?vec3(.19,.38,.19):q<2.5?vec3(.545,.675,.06):vec3(.65,.76,.16);
    if(paper>.5){vec2 f=fract(p/cell);o=mix(o,vec3(.60,.70,.18),(1.-step(.14,f.x)*step(.14,f.y))*.30);}A=max(a,gr*step(q,2.5));}
}else if(mode<6.5){ 
  vec2 of=vec2(2.6,-1.9)*k/px;vec4 c1=col(u),c2=col(u+of);float a1=body(u),a2=body(u+of),g=H/125.;vec3 i1=1.-c1.rgb,i2=1.-c2.rgb;
  float pk=clamp(i1.g*1.05+i1.b*.22-i1.r*.35,0.,1.)*a1,bl=clamp(i2.r*1.25+.05*step(.2,i2.r),0.,1.)*a2;bl=max(bl,texture2D(D,u+of).b*.92);
  pk=max(pk,ground(u)*.30);float gz=.86+.14*vn(p/(1.7*k));
  o=vec3(.965,.945,.90);o*=mix(vec3(1.),vec3(1.,.42,.36),dots(p,g,1.31,pk)*gz);o*=mix(vec3(1.),vec3(.10,.42,.60),dots(p,g,.26,bl)*gz);
  A=max(max(a1,a2),step(.5,dots(p,g,1.31,ground(u)*.30)));
}else if(mode>8.5){ 
  vec4 d=texture2D(D,u);float a=body(u),L=d.r/max(d.a,.001),ln=smoothstep(.35,.6,d.b),bk=smoothstep(.54,.52,L);bk=max(bk,(1.-smoothstep(.45,.55,d.g))*smoothstep(.80,.78,L));
  float x=max(bk,ln);float rim=0.;for(int i=0;i<12;i++){float t=float(i)*.5236;rim=max(rim,body(u+vec2(cos(t),sin(t))*5.5*k/px));}
  o=mix(vec3(1.),vec3(1.-x),a);A=max(a,rim);
}else if(mode>7.5){ 
  vec4 s=texture2D(C,u)*.24;for(int i=0;i<8;i++){float t=float(i)*.7854;s+=texture2D(C,u+vec2(cos(t),sin(t))*.85*H/78./px)*.095;}float g0=smoothstep(.5,.95,s.a);vec4 q=vec4(s.rgb,s.a)*g0*9.;
  for(int i=0;i<24;i++){float t=float(i)*2.39996,r=(1.2+float(i)*.32)*H/78.;vec4 c=texture2D(C,u+vec2(cos(t),sin(t))*r/px);q+=c*smoothstep(.5,.95,c.a)*mix(.35,.02,g0);}
  vec3 m=q.rgb/max(q.a,.0001);float a=texture2D(M,u).a,in_=0.;
  for(int i=0;i<56;i++){float t=float(i)*2.39996,r=sqrt((float(i)+.5)/56.)*.050*H;in_+=texture2D(M,u+vec2(cos(t),sin(t))*r/px).a/56.;}
  float rm=1.-smoothstep(.46,1.,in_);m=mix(vec3(lum(m)),m,1.08);m=mix(m,vec3(lum(m))*vec3(.97,.97,1.03),rm*.20)*mix(1.,.56,rm);float sh=ground(u)*.34*step(texture2D(D,u).a,.01);
  bg=vec3(.62,.72,.80);o=mix(paper>.5?bg*(1.-sh):vec3(.08,.08,.1),m,a);A=max(a,sh*step(a,.5));if(paper<.5)o=mix(vec3(.08,.08,.1),m,a/max(A,.001));
}else{ 
  vec2 wv=vec2(h1(vec2(seed,1.)),h1(vec2(seed,2.)))-.5;u+=wv*vec2(1.2,3.)*k/px;vec4 c=vec4(0.);for(int i=0;i<5;i++){float t=float(i)*1.2566;c+=col(u+vec2(cos(t),sin(t))*.9*k/px)/5.;}float a=body(u);
  float L=dot(c.rgb,vec3(.10,.56,.34));L=smoothstep(.02,.86,L);float b0=.40-.22*length(v-vec2(.5,.45))+.05*vn(p/(60.*k));b0*=1.-.55*ground(u);float x=mix(b0,L,a);
  float fl=.94+.09*h1(vec2(seed,5.));x=x*fl+(h1(p/k+seed*17.)-.5)*.13;float sx=h1(vec2(floor(seed/5.),8.));if(paper>.5&&abs(v.x-sx)<.6*k/px.x&&vn(vec2(v.y*9.,seed))>.35)x+=.22;
  if(paper>.5){x*=smoothstep(.78,.42,length((v-.5)*vec2(min(1.,px.x/px.y),1.)*vec2(1.12,1.)));if(vn(p/(4.*k)+seed*23.)>.972)x*=.4;}
  o=mix(vec3(.055,.048,.045),vec3(.96,.93,.87),clamp(x,0.,1.));A=max(a,ground(u)*.4);
}
A=paper>.5?1.:clamp(A,0.,1.);gl_FragColor=vec4(clamp(o,0.,1.)*A,A);}`;
const NB = [[-1, 0], [-1, 1], [0, 1], [1, 1], [1, 0], [1, -1], [0, -1], [-1, -1]];
function dp(P, e) {
  if (P.length < 3) return P;
  const [a, b] = [P[0], P[P.length - 1]], vx = b[0] - a[0], vy = b[1] - a[1], n = Math.hypot(vx, vy);
  let k = 0, m = 0;
  for (let i = 1; i < P.length - 1; i++) {
    const x = P[i][0] - a[0], y = P[i][1] - a[1], d = n < 1e-6 ? Math.hypot(x, y) : Math.abs(vx * y - vy * x) / n;
    if (d > m) {
      m = d;
      k = i;
    }
  }
  return m > e ? [...dp(P.slice(0, k + 1), e).slice(0, -1), ...dp(P.slice(k), e)] : [a, b];
}
function facets(A, w, h, e = 2) {
  const on = (x, y) => x >= 0 && y >= 0 && x < w && y < h && A[(y * w + x) * 4 + 3] > 150, seen = new Uint8Array(w * h), out = [];
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    if (seen[y * w + x] || !on(x, y)) continue;
    const S = [[x, y]];
    seen[y * w + x] = 1;
    let n = 0;
    while (S.length) {
      const [a, b] = S.pop();
      n++;
      for (const [i, j] of NB) {
        const X = a + i, Y = b + j;
        if (on(X, Y) && !seen[Y * w + X]) {
          seen[Y * w + X] = 1;
          S.push([X, Y]);
        }
      }
    }
    if (n < 10) continue;
    let P = [], p = [x, y], d = 0;
    for (let s = 0; s < 4e3; s++) {
      P.push(p);
      let k = 0;
      for (; k < 8; k++) {
        const j = (d + k) % 8, X = p[0] + NB[j][0], Y = p[1] + NB[j][1];
        if (on(X, Y)) {
          p = [X, Y];
          d = (j + 5) % 8;
          break;
        }
      }
      if (k === 8 || p[0] === x && p[1] === y) break;
    }
    let c = 0, m = 0;
    const mx = P.reduce((s, q) => s + q[0], 0) / P.length, my = P.reduce((s, q) => s + q[1], 0) / P.length;
    P.forEach((q, i) => {
      const r = Math.hypot(q[0] - mx, q[1] - my);
      if (r > m) {
        m = r;
        c = i;
      }
    });
    P = [...P.slice(c), ...P.slice(0, c)];
    P.push(P[0]);
    const Q = dp(P, Math.min(e, Math.max(0.9, P.length * 0.03)));
    if (Q.length > 3) out.push(Q.slice(0, -1));
  }
  return out;
}
function makeLook(T, R, q) {
  let a = null, b = null, seed = 1, key = "", mc = null, mt = null, buf = null;
  const size = new T.Vector2(), cc = new T.Color();
  const U = { C: { value: null }, D: { value: null }, M: { value: null }, px: { value: new T.Vector2() }, mode: { value: 0 }, paper: { value: 1 }, seed: { value: 1 }, burst: { value: 0 }, cell: { value: 1 }, k: { value: 1 } };
  const m = new T.ShaderMaterial({ uniforms: U, vertexShader: "varying vec2 v;void main(){v=uv;gl_Position=vec4(position.xy,0.,1.);}", fragmentShader: FS, depthTest: false, depthWrite: false, transparent: true, blending: T.CustomBlending, blendSrc: T.OneFactor, blendDst: T.OneMinusSrcAlphaFactor }), scene = new T.Scene(), flat = new T.OrthographicCamera(-1, 1, 1, -1, 0, 1), quad = new T.Mesh(new T.PlaneGeometry(2, 2), m);
  quad.frustumCulled = false;
  scene.add(quad);
  const drop = () => {
    a?.dispose();
    b?.dispose();
    mt?.dispose();
    mt = null;
    a = b = null;
    key = "";
  };
  return { next() {
    seed = (seed + 1) % 997;
  }, get seed() {
    return seed;
  }, drop, draw(S, cam, { paper = true, burst = 0 } = {}) {
    const n = q.cfg.look || "原样";
    if (n === "原样") {
      if (a) drop();
      R.render(S, cam);
      return;
    }
    R.getDrawingBufferSize(size);
    const n64 = n === "N64", rows = ROWS[n], cell = n64 ? size.y / N64R : rows ? Math.max(2, Math.round(size.y / rows)) : 1, w = Math.ceil(size.x / cell), h = Math.ceil(size.y / cell), K = [n, w, h].join();
    if (K !== key) {
      drop();
      const o = { samples: 4, minFilter: rows ? T.NearestFilter : T.LinearFilter, magFilter: rows ? T.NearestFilter : T.LinearFilter, generateMipmaps: false };
      a = new T.WebGLRenderTarget(w, h, o);
      b = new T.WebGLRenderTarget(w, h, o);
      key = K;
    }
    const ac = R.autoClear, al = R.getClearAlpha(), st = R.getScissorTest(), L = q.lineU, w0 = L.w.value;
    R.getClearColor(cc);
    R.autoClear = true;
    L.w.value = rows ? 1.25 * 2 / h : w0 * ({ "N64": 0.7, "黑白漫画": 1.12, "原画稿": 0.95, "默片": 1.1 }[n] || 1);
    R.setClearColor(0, 0);
    R.setRenderTarget(a);
    R.render(S, cam);
    const hid = [];
    S.traverse((x) => {
      if (x.material?.isShadowMaterial && x.visible) {
        x.visible = false;
        hid.push(x);
      }
    });
    R.shadowMap.autoUpdate = false;
    q.data(1);
    R.setRenderTarget(b);
    R.render(S, cam);
    q.data(0);
    R.shadowMap.autoUpdate = true;
    hid.forEach((x) => x.visible = true);
    if (n64) {
      if (!buf || buf.length !== w * h * 4) buf = new Uint8Array(w * h * 4);
      R.readRenderTargetPixels(a, 0, 0, w, h, buf);
      mc = mc || document.createElement("canvas");
      if (!mt || mc.width !== size.x || mc.height !== size.y) {
        mc.width = size.x;
        mc.height = size.y;
        mt?.dispose();
        mt = new T.CanvasTexture(mc);
        mt.generateMipmaps = false;
        mt.minFilter = mt.magFilter = T.LinearFilter;
      }
      const g = mc.getContext("2d");
      g.clearRect(0, 0, mc.width, mc.height);
      g.lineJoin = "miter";
      g.miterLimit = 3;
      g.lineWidth = cell * 0.9;
      for (const P of facets(buf, w, h)) {
        g.beginPath();
        P.forEach(([x, y], i) => g[i ? "lineTo" : "moveTo"]((x + 0.5) * mc.width / w, mc.height - (y + 0.5) * mc.height / h));
        g.closePath();
        g.fill();
        g.stroke();
      }
      mt.needsUpdate = true;
      U.M.value = mt;
    }
    R.setRenderTarget(null);
    R.setClearColor(cc, al);
    R.autoClear = ac;
    R.setScissorTest(st);
    L.w.value = w0;
    U.C.value = a.texture;
    U.D.value = b.texture;
    U.px.value.set(w * cell, h * cell);
    U.mode.value = LOOKS.indexOf(n);
    U.paper.value = paper ? 1 : 0;
    U.seed.value = seed;
    U.burst.value = burst;
    U.cell.value = cell;
    U.k.value = size.y / 940;
    R.render(scene, flat);
  } };
}
export {
  LOOKS,
  facets,
  makeLook
};
