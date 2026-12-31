# Makes the loops of Monke Land out of three public domain (CC0) recordings from OpenGameArt: crickets by Wolfgang_, wind whoosh loop by SketchMan3, Loopable Dungeon Ambience by JaggedStone.
# usage: make_land_ambience.py <folder with crickets.mp3 wind.ogg cave.ogg> <Snd folder>
import sys, subprocess, numpy as np
src, out = sys.argv[1:3]; R = 44100
def load(f): return np.frombuffer(subprocess.run(['ffmpeg','-v','error','-i',f'{src}/{f}','-ac','2','-ar',str(R),'-f','f32le','-'],capture_output=True,check=True).stdout,'<f4').reshape(-1,2).astype(float)
def loop(x, n, speed=1., at=0, fade=1.2):
    """n samples of x at another speed, blended over its own seam, itself a loop of n samples."""
    k = int(len(x)/speed); t = np.arange(k)*speed; x = np.stack([np.interp(t, np.arange(len(x)), x[:,c]) for c in (0,1)],1); f = int(fade*R); w = np.sqrt(np.linspace(0,1,f))[:,None]
    y = np.zeros((n+k,2)); p = 0
    while p < n: # each copy fades in over the end of the one before
        c = x.copy(); c[:f] *= w; c[-f:] *= w[::-1]; y[p:p+k] += c[:len(y)-p]; p += k-f
    z = y[:n].copy(); h = y[n:n+f]*w[::-1]; z[:f] = z[:f]*w + h[:f] ; return np.roll(z, at, 0)
def slow(n, turns, lo, hi, ph=0): return (lo+(hi-lo)*(.5+.5*np.sin(np.arange(n)/n*2*np.pi*turns+ph)))[:,None] # whole turns, so it loops too
def lows(x, hz): # one pole high pass, run twice round so the loop closes
    F = np.fft.rfft(x,axis=0); f = np.fft.rfftfreq(len(x),1/R)[:,None]; return np.fft.irfft(F*(f/np.sqrt(f*f+hz*hz)),len(x),axis=0)
def save(x, name, rms, peak=.5):
    x = x/np.sqrt((x**2).mean())*rms; x = np.tanh(x/peak)*peak; x16 = (x*32767).astype('<i2'); subprocess.run(['ffmpeg','-y','-v','error','-f','s16le','-ar',str(R),'-ac','2','-i','-','-c:a','libvorbis','-q:a','4',f'{out}/{name}.ogg'],input=x16.tobytes(),check=True)
    b = np.sqrt((x[:len(x)//R*R]**2).reshape(-1,R*2).mean(1)); print(name, round(len(x)/R,1),'s  seconds from',round(20*np.log10(b.min()),1),'to',round(20*np.log10(b.max()),1),'dB, step at the seam',round(float(abs(x[0]-x[-1]).max()),4))
cr, wi, ca = load('crickets.mp3'), load('wind.ogg'), load('cave.ogg'); n = 47*R; unit = lambda x: x/np.sqrt((x**2).mean())
gust = lambda: unit(lows(loop(wi,n,1.0),60)*slow(n,2,.4,1)+.8*lows(loop(wi,n,1.9,R*3),90)*slow(n,5,.1,1,1.3)+.45*lows(loop(wi,n,3.1,R*9),150)[:,::-1]*slow(n,7,0,1,3.9))
save(unit(loop(cr,n,1))*slow(n,3,.45,1)+.55*unit(loop(cr,n,.83,R*7))[:,::-1]*slow(n,4,.1,1,2)+.5*gust(), 'ambience_forest', .035)
save(gust(), 'ambience_wind', .05)
m = len(ca); q = R//8; cs = np.cumsum(np.pad((ca**2).mean(1),(q+1,q),'edge')); e = np.sqrt(np.maximum(cs[2*q:]-cs[:-2*q],0)[:m]/(2*q)); mid = np.median(e); c2 = ca*np.minimum(1,(mid*2/np.maximum(e,1e-6)))[:,None]; f = 2*R; w = np.sqrt(np.linspace(0,1,f))[:,None]; z = lows(c2,45); z[:f] = z[:f]*w+z[-f:]*w[::-1]; save(z[:-f], 'ambience_cave', .04)
