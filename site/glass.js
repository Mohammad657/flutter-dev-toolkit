// One piece of glass that changes its form with the page: the sheets of a contract, the toolkit as a ribbon, a server, a phone, a globe, wheels, blocks, a terminal.
// Every form is a distance function, drawn by the graphics card. No library. wait: the first picture is needed at once (for still pictures).
function studio(cv,wait){
var gl=cv.getContext('webgl',{antialias:false,alpha:false,powerPreference:'high-performance'});if(!gl)return null;
var V='attribute vec2 a;void main(){gl_Position=vec4(a,0.,1.);}',F=[
'precision highp float;uniform vec2 R,S,J;uniform mat3 Q;uniform float A,B,X,Z,E,M,T,K;uniform vec3 C,D;',
'float cov=0.;float h21(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}',
'mat2 rt(float a){float c=cos(a),s=sin(a);return mat2(c,s,-s,c);}',
'float bx(vec3 p,vec3 b,float r){vec3 q=abs(p)-b+r;return length(max(q,0.))+min(max(q.x,max(q.y,q.z)),0.)-r;}',
'float bx2(vec2 p,vec2 b,float r){vec2 q=abs(p)-b+r;return length(max(q,0.))+min(max(q.x,q.y),0.)-r;}',
'float slab(vec3 p,vec2 b,float r,float h,float e){float d=bx2(p.xy,b,r);vec2 w=vec2(d,abs(p.z)-h)+e;return min(max(w.x,w.y),0.)+length(max(w,0.))-e;}',
'float ribbon(vec3 p){float a=atan(p.y,p.x);vec2 q=vec2(length(p.xy)-1.02,p.z);q=rt(a*1.5+T*.22)*q;return bx2(q,vec2(.44,.085),.08)*.62;}',
'vec3 sh(vec3 p,float i){p.z-=(i-1.)*.36;p.xy=rt((i-1.)*-.15)*p.xy;p.x-=(i-1.)*.16;return p;}',
'float sheets(vec3 p){float d=9.;for(int i=0;i<3;i++){vec3 q=sh(p,float(i));d=min(d,slab(q,vec2(.80,1.06),.15,.055,.05));}return d;}',
'float server(vec3 p){float d=9.;for(int i=0;i<3;i++){vec3 q=p;q.y-=(float(i)-1.)*.66;d=min(d,bx(q,vec3(1.08,.25,.62),.12));}return d;}',
'float phone(vec3 p){return slab(p,vec2(.64,1.30),.20,.095,.075);}',
'float globe(vec3 p){vec3 q=p;q.yz=rt(1.15)*q.yz;q.xy=rt(T*.2)*q.xy;float t=length(vec2(length(q.xy)-1.26,q.z*1.0))-.045;return min(length(p)-.84,t);}',
'float wheel(vec3 p,float R,float n,float a){float r=length(p.xy),g=atan(p.y,p.x)+a;float t=R+.105*smoothstep(-.45,.45,cos(g*n));float d=max(r-t,.27*R-r);vec2 w=vec2(d*.72,abs(p.z)-.17)+.055;return min(max(w.x,w.y),0.)+length(max(w,0.))-.055;}',
'float wheels(vec3 p){p.z*=1.;return min(wheel(p-vec3(-.40,.34,0.),.74,12.,T*.35),wheel(p-vec3(.735,-.52,0.),.47,8.,-T*.525+.16));}',
'float blocks(vec3 p){vec3 q=abs(p)-.50-.035*sin(T*.9);return bx(q,vec3(.43),.10);}',
'float term(vec3 p){return slab(p,vec2(1.28,.88),.16,.085,.07);}',
'',
'float map(vec3 p){float w=X*(1.-X)*4.;if(X<.001)return FA(p);p+=w*.085*sin(p.yzx*3.1+T*1.3);float d=mix(FA(p),FB(p),X);return (d-w*.05)*mix(1.,.72,w);}',
'vec3 nor(vec3 p){vec3 n=vec3(0.);for(int i=0;i<4;i++){vec3 e=i==0?vec3(1.,-1.,-1.):i==1?vec3(-1.,-1.,1.):i==2?vec3(-1.,1.,-1.):vec3(1.);n+=e*map(p+e*.0016);}return normalize(n);}',
'float sq(vec2 p,vec2 b,float s){vec2 d=abs(p)-b;return 1.-smoothstep(-s,s,max(d.x,d.y));}',
// the room: a white soft box above, two coloured walls of light, and a glow behind the glass
'vec3 env(vec3 d){d=Q*d;vec3 c=mix(vec3(.004,.005,.008),vec3(.020,.024,.036),smoothstep(-.6,1.,d.y));',
'if(d.y>.02){vec2 q=d.xz/d.y;c+=vec3(1.,1.,1.04)*3.6*sq(q-vec2(-.1,.7),vec2(1.35,.34),.12);c+=vec3(1.)*.9*sq(q-vec2(.3,-1.3),vec2(2.4,.10),.09);}',
'if(d.x<-.02){vec2 q=d.yz/-d.x;c+=C*2.6*sq(q-vec2(.15,.2),vec2(1.6,.26),.12);}if(d.x>.02){vec2 q=d.yz/d.x;c+=D*2.4*sq(q-vec2(-.1,.1),vec2(1.5,.20),.12);}',
'if(d.y<-.02){vec2 q=d.xz/-d.y;c+=mix(C,D,.5)*.75*sq(q-vec2(0.,.3),vec2(1.7,.4),.4);}',
'float b=max(-d.z,0.);c+=C*.52*pow(b*max(1.-length(d.xy-vec2(-.34,.12))*1.15,0.),2.)+D*.52*pow(b*max(1.-length(d.xy-vec2(.36,-.14))*1.15,0.),2.);return c*K;}',
'MARKS',
'vec3 glass(vec3 p,vec3 v,out float al){vec3 n=nor(p),r=reflect(v,n);float nv=clamp(-dot(n,v),0.,1.),f=.045+.955*pow(1.-nv,5.);',
'vec3 film=.5+.5*cos(6.2832*(vec3(0.,.33,.67)+nv*1.35+p.y*.22+p.x*.12));vec3 c=env(r)*(f*1.5+.05)*mix(vec3(1.),film*1.7,.38);',
'vec3 rd=refract(v,n,1./1.30);float t=.03;for(int i=0;i<64;i++){float h=-map(p+rd*t);if(h<.0012)break;t+=max(h*1.25,.008);if(t>3.)break;}vec3 e=p+rd*t,m=-nor(e);',
'vec3 a=refract(rd,m,1.255),b=refract(rd,m,1.30),g=refract(rd,m,1.345);if(dot(a,a)<.01)a=reflect(rd,m);if(dot(b,b)<.01)b=reflect(rd,m);if(dot(g,g)<.01)g=reflect(rd,m);',
'vec3 in3=vec3(env(a).r,env(b).g,env(g).b);vec3 tint=exp(-t*(vec3(1.05)-mix(C,D,.5+.5*n.x)*.75)*.75);c+=in3*tint*tint*(1.-f)*1.35;c+=mix(C,D,smoothstep(-.8,.8,p.x))*(1.-exp(-t*.55))*.085*K;',
'c+=film*pow(1.-nv,2.5)*.10*K;vec3 mk=X<.5?markA(p,n)*(1.-X*2.):markB(p,n)*(X*2.-1.);cov*=abs(X*2.-1.);c=mix(c,c*.16,cov)+mk*K;al=1.;return c;}',
'vec3 back(vec2 u){vec2 q=u-S;vec3 c=vec3(.0020,.0024,.0036);c+=C*.022*exp(-dot(q+vec2(.55,-.1),q+vec2(.55,-.1))*1.1)*K;c+=D*.018*exp(-dot(q-vec2(.6,-.15),q-vec2(.6,-.15))*1.2)*K;vec2 f=(q+vec2(0.,1.5/6.*Z+.10))*vec2(.9,5.5);c+=mix(C,D,smoothstep(-.9,.9,q.x))*.018*exp(-dot(f,f)*.9)*K;return c;}',
'vec3 aces(vec3 x){return clamp((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14),0.,1.);}',
'vec3 ray(vec2 u){vec3 bg=back(u);vec3 o=Q_*vec3(0.,0.,6.),d=normalize(vec3(u-S,-Z));d=Q_*d;float b=dot(o,d),q=dot(o,o)-2.56,h=b*b-q;if(h<0.)return bg;h=sqrt(h);float t=-b-h,far=-b+h;for(int i=0;i<84;i++){float s=map(o+d*t);if(s<.0011){float a;vec3 c=glass(o+d*t,d,a);return c+bg*.35;}t+=s*.93;if(t>far)break;}return bg;}',
'void main(){vec3 c=aces(ray((2.*(gl_FragCoord.xy+J)-R)/R.y)*1.2);vec2 v=gl_FragCoord.xy/R-.5;c*=1.-dot(v,v)*.5;c=pow(c,vec3(1./2.2))*M;c+=(h21(gl_FragCoord.xy+fract(T)*7.)-.5)/160.;gl_FragColor=vec4(c,1.);}'].join('\n').replace(/Q_/g,'P').replace('uniform mat3 Q;','uniform mat3 Q,P;');
// what is written on the glass and shines, by form
var MARK={1:'vec3 q=sh(p,2.);if(q.z>.045&&n.z>.8){float y=(q.y-.78)/-.2,r=floor(y);if(r>=0.&&r<8.){float w=.30+.24*h21(vec2(r,3.));float f=abs(fract(y)-.5);c+=(r<.5?D:vec3(.85,.9,1.))*(1.-smoothstep(.09,.13,f))*step(-.60,q.x)*(1.-smoothstep(-.01,.01,q.x+.60-w*2.))*(r<.5?1.5:.42);}}',
2:'for(int k=0;k<3;k++){float y=p.y-(float(k)-1.)*.66;if(abs(y)<.24&&p.z>.58){float on=.55+.45*sin(T*(3.+float(k)*1.7)+float(k)*2.);c+=mix(vec3(.2,1.,.55),D,step(1.5,float(k)))*2.2*(1.-smoothstep(.030,.042,length(vec2(p.x+.84,y))))*on;c+=vec3(.8,.88,1.)*.38*sq(vec2(p.x-.18,abs(y)-.055),vec2(.62,.012),.006);c+=D*1.1*sq(vec2(p.x+.56,y),vec2(.09,.012),.006);}}',
3:'if(p.z>.07&&n.z>.7){vec2 q=p.xy;float in_=1.-smoothstep(-.012,.012,bx2(q,vec2(.565,1.225),.15));vec3 s=mix(vec3(.018,.028,.060),vec3(.05,.09,.20),smoothstep(1.2,-1.2,q.y));s+=vec3(.95)*sq(q-vec2(-.20,.93),vec2(.24,.036),.006);for(int k=0;k<4;k++){float fk=float(k);float up=smoothstep(0.,1.,clamp(E*5.-fk*.9,0.,1.));vec2 r=q-vec2(0.,.50-fk*.42-(1.-up)*.25);vec3 card=vec3(.085,.12,.21)*(1.-smoothstep(-.008,.008,bx2(r,vec2(.47,.17),.06)));card+=(k==0?C:k==1?D:k==2?vec3(.15,.85,.55):vec3(.75,.45,1.))*.95*(1.-smoothstep(-.006,.006,bx2(r-vec2(-.31,0.),vec2(.10,.10),.04)));card+=vec3(.75)*sq(r-vec2(.04,.045),vec2(.18,.018),.005)+vec3(.30)*sq(r-vec2(-.01,-.045),vec2(.13,.014),.005);s+=card*up;}c+=s*in_*1.15;cov=in_*.93;}',
4:'float r=length(p);if(r<.9){vec3 q=normalize(p);q.xz=rt(T*.12)*q.xz;float la=abs(fract(asin(q.y)*3.2)-.5),lo=abs(fract(atan(q.z,q.x)*2.55)-.5);float g=(1.-smoothstep(.012,.030,la))+(1.-smoothstep(.012,.030,lo))*smoothstep(1.,.8,abs(q.y));c+=D*g*.55*E;}else{c+=D*.55*E;cov=.5;}',
7:'if(p.z>.06&&n.z>.7){float in_=1.-smoothstep(-.012,.012,bx2(p.xy,vec2(1.205,.805),.11));vec3 s=mix(vec3(.014,.020,.034),vec3(.03,.05,.10),smoothstep(.9,-.9,p.y));for(int k=0;k<3;k++)s+=(k==0?vec3(1.,.36,.28):k==1?D:vec3(.2,.9,.5))*.8*(1.-smoothstep(.030,.040,length(p.xy-vec2(-1.02+float(k)*.13,.63))));vec2 q=p.xy-vec2(-.93,.22);q.y=abs(q.y);float ch=abs(dot(q-vec2(.0,.17),normalize(vec2(.17,.17))));s+=D*1.5*(1.-smoothstep(.022,.034,ch))*step(-.01,q.x)*step(q.x,.18)*step(q.y,.18);for(int k=0;k<3;k++){float w=k==0?.42:k==1?.62:.34;float up=step(float(k)*.25+.1,E);s+=(k==0?vec3(.95):vec3(.42,.50,.62))*up*sq(p.xy-vec2(-.62+w,.22-float(k)*.27),vec2(w,.026),.006);}s+=C*1.6*sq(p.xy-vec2(-.88,-.56),vec2(.05,.075),.006)*step(0.,sin(T*5.));c+=s*in_*1.15;cov=in_*.93;}'},NAME=['ribbon','sheets','server','phone','globe','wheels','blocks','term'];
function mark(n,i){return 'vec3 mark'+n+'(vec3 p,vec3 n){vec3 c=vec3(0.);cov=0.;'+(MARK[i]||'')+'return c;}';}
var N=['R','S','J','Q','P','A','B','X','Z','E','M','T','K','C','D'],levels=[ [4,1],[1,1],[1,.7],[1,.5] ],level=0,fast=gl.getExtension('KHR_parallel_shader_compile'),made={},line=[];
function make(a,b){var key=a+'-'+b;if(made[key])return made[key];var p=gl.createProgram(),src=F.replace('MARKS',mark('A',a)+'\n'+mark('B',b)).replace(/\bFA\(/g,NAME[a]+'(').replace(/\bFB\(/g,NAME[b]+'('),m=made[key]={p:p,u:null};
[ [gl.VERTEX_SHADER,V],[gl.FRAGMENT_SHADER,src] ].forEach(function(s){var x=gl.createShader(s[0]);gl.shaderSource(x,s[1]);gl.compileShader(x);gl.attachShader(p,x);m.x=x;});gl.bindAttribLocation(p,0,'a');gl.linkProgram(p);return m;}
function done(m){if(m.u)return true;if(fast&&!wait&&!gl.getProgramParameter(m.p,fast.COMPLETION_STATUS_KHR))return false;if(!gl.getProgramParameter(m.p,gl.LINK_STATUS))throw new Error(gl.getShaderInfoLog(m.x)||gl.getProgramInfoLog(m.p));m.u={};N.forEach(function(n){m.u[n]=gl.getUniformLocation(m.p,n);});return true;}
gl.bindBuffer(gl.ARRAY_BUFFER,gl.createBuffer());gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,3,-1,-1,3]),gl.STATIC_DRAW);gl.enableVertexAttribArray(0);gl.vertexAttribPointer(0,2,gl.FLOAT,false,0,0);
var slow=0,n=0,bit=new Uint8Array(4),api={
// the browser prepares the drawings beside the page, so nothing waits for them. pairs: in the order in which they are needed
prepare:function(pairs){line=pairs;},
next:function(){for(var i=0;i<line.length;i++)if(!done(make(line[i][0],line[i][1])))return;},
ready:function(a,b){return done(make(a,b));},
level:function(){return level;},
bench:function(c){for(level=0;level<3;level++){for(var i=0,a;i<2;i++){a=performance.now();api.draw(c);gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,bit);}if(performance.now()-a<[8,10,11][level])break;}return level;},
pace:function(ms){n++;if(n<12||document.hidden)return false;slow=slow*.92+ms*.08;if(slow>45&&n>50){if(level<3){level++;n=0;slow=0;}else return true;}return false;},
draw:function(c){var q=levels[level],d=Math.min(devicePixelRatio||1,q[0]===4?1:1.5)*q[1],w=Math.round(cv.clientWidth*d),h=Math.round(cv.clientHeight*d);if(cv.width!==w||cv.height!==h){cv.width=w;cv.height=h;}gl.viewport(0,0,w,h);var P=make(c.a,c.b),u=P.u;gl.useProgram(P.p);
var cy=Math.cos(c.yaw),sy=Math.sin(c.yaw),cx=Math.cos(c.tip),sx=Math.sin(c.tip),m=[cy,sx*sy,-cx*sy,0,cx,sx,sy,-sx*cy,cx*cy],t=[m[0],m[3],m[6],m[1],m[4],m[7],m[2],m[5],m[8]];
gl.uniformMatrix3fv(u.Q,false,m);gl.uniformMatrix3fv(u.P,false,t);gl.uniform2f(u.R,w,h);gl.uniform2fv(u.S,c.s);gl.uniform1f(u.A,c.a);gl.uniform1f(u.B,c.b);gl.uniform1f(u.X,c.x);gl.uniform1f(u.Z,c.z);gl.uniform1f(u.E,c.e);gl.uniform1f(u.M,c.m);gl.uniform1f(u.T,c.t);gl.uniform1f(u.K,c.k);gl.uniform3fv(u.C,c.c1);gl.uniform3fv(u.D,c.c2);for(var i=0;i<q[0];i++){gl.uniform2f(u.J,q[0]===4?[-.125,.375,.125,-.375][i]:0,q[0]===4?[-.375,-.125,.375,.125][i]:0);if(i){gl.enable(gl.BLEND);gl.blendColor(0,0,0,1/(i+1));gl.blendFunc(gl.CONSTANT_ALPHA,gl.ONE_MINUS_CONSTANT_ALPHA);}else gl.disable(gl.BLEND);gl.drawArrays(gl.TRIANGLES,0,3);}}};return api;}
