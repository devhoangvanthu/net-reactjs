import { useState } from 'react';
import { Camera, Check, ChevronRight, CircleUserRound, ImagePlus, LoaderCircle, ScanFace, ShieldCheck, Sparkles, Upload, Users, X } from 'lucide-react';

const API = import.meta.env.VITE_API_URL ?? 'http://localhost:5000';

type ApiError = { error?: string; title?: string };

function errorMessage(data: ApiError, status: number) {
  return data.error ?? data.title ?? `Request failed (${status}). Is the API running?`;
}

function ImageUpload({ label, hint, file, onFile, icon }: { label: string; hint: string; file: File | null; onFile: (file: File | null) => void; icon: React.ReactNode }) {
  const [dragging, setDragging] = useState(false);
  return <label className={`upload ${dragging ? 'dragging' : ''} ${file ? 'has-file' : ''}`} onDragOver={e => { e.preventDefault(); setDragging(true); }} onDragLeave={() => setDragging(false)} onDrop={e => { e.preventDefault(); setDragging(false); onFile(e.dataTransfer.files[0] ?? null); }}>
    <input type="file" accept="image/*" onChange={e => onFile(e.target.files?.[0] ?? null)} />
    {file ? <img className="upload-preview" src={URL.createObjectURL(file)} alt={`${label} preview`} /> : <span className="upload-icon">{icon}</span>}
    <span className="upload-label">{file ? file.name : label}</span><span className="upload-hint">{file ? 'Click to replace image' : hint}</span>
  </label>;
}

export default function App() {
  const [username, setUsername] = useState('');
  const [profilePhoto, setProfilePhoto] = useState<File | null>(null);
  const [groupPhoto, setGroupPhoto] = useState<File | null>(null);
  const [profileResult, setProfileResult] = useState<string | null>(null);
  const [matchResult, setMatchResult] = useState<{ found: boolean; matchCount: number; annotatedImage: string } | null>(null);
  const [busy, setBusy] = useState<'profile' | 'match' | null>(null);
  const [error, setError] = useState('');

  async function submitProfile() {
    if (!username.trim() || !profilePhoto) { setError('Enter a username and choose a profile photo first.'); return; }
    setBusy('profile'); setError(''); setProfileResult(null);
    const form = new FormData(); form.append('username', username); form.append('photo', profilePhoto);
    try {
      const response = await fetch(`${API}/api/users/recognize`, { method: 'POST', body: form });
      const data = await response.json();
      if (!response.ok) throw new Error(errorMessage(data, response.status));
      setProfileResult(`${data.username} · ${data.faceCount} face detected`);
    } catch (e) { setError(e instanceof Error ? e.message : 'Could not recognize this profile photo.'); }
    finally { setBusy(null); }
  }

  async function submitMatch() {
    if (!username.trim() || !profilePhoto || !groupPhoto) { setError('Enter a username and choose both photos first.'); return; }
    setBusy('match'); setError(''); setMatchResult(null);
    const form = new FormData(); form.append('username', username); form.append('profilePhoto', profilePhoto); form.append('groupPhoto', groupPhoto);
    try {
      const response = await fetch(`${API}/api/users/locate`, { method: 'POST', body: form });
      const data = await response.json();
      if (!response.ok) throw new Error(errorMessage(data, response.status));
      setMatchResult(data);
    } catch (e) { setError(e instanceof Error ? e.message : 'Could not scan the group photo.'); }
    finally { setBusy(null); }
  }

  return <main className="page-shell">
    <header className="topbar"><a className="brand" href="#"><span className="brand-mark"><ScanFace size={21} /></span> face<span>finder</span></a><span className="privacy"><ShieldCheck size={15} /> Photos processed locally</span></header>
    <section className="intro"><div className="eyebrow"><Sparkles size={14} /> SMART FACE MATCHING</div><h1>Find your person<br />in a <span>crowd.</span></h1><p>Verify a profile photo, then locate the same person in a group picture with a clear visual highlight.</p></section>
    <div className="workspace">
      <section className="card setup-card"><div className="card-heading"><div className="step">01</div><div><h2>Set up a profile</h2><p>Choose the person you want to find.</p></div></div>
        <label className="field-label" htmlFor="username">USERNAME</label><div className="input-wrap"><CircleUserRound size={18} /><input id="username" value={username} onChange={e => setUsername(e.target.value)} placeholder="e.g. Alex Morgan" /></div>
        <ImageUpload label="Upload profile photo" hint="A clear photo with one face · JPG, PNG" file={profilePhoto} onFile={setProfilePhoto} icon={<ImagePlus size={23} />} />
        <button className="button secondary" onClick={submitProfile} disabled={busy !== null}>{busy === 'profile' ? <LoaderCircle className="spin" size={17} /> : <ScanFace size={17} />}{busy === 'profile' ? 'Checking photo…' : 'Recognize profile'}<ChevronRight size={16} /></button>
        {profileResult && <div className="success-note"><Check size={16} /> {profileResult}</div>}
      </section>
      <div className="connector"><span><ChevronRight size={20} /></span></div>
      <section className="card find-card"><div className="card-heading"><div className="step">02</div><div><h2>Find in a crowd</h2><p>Upload a group photo to find a match.</p></div></div>
        <ImageUpload label="Upload group photo" hint="Include several people · JPG, PNG" file={groupPhoto} onFile={setGroupPhoto} icon={<Users size={23} />} />
        <button className="button primary" onClick={submitMatch} disabled={busy !== null}>{busy === 'match' ? <LoaderCircle className="spin" size={17} /> : <Camera size={17} />}{busy === 'match' ? 'Scanning photo…' : 'Find this person'}<ChevronRight size={16} /></button>
        <div className="hint"><ShieldCheck size={15} /> Images are analyzed in memory and aren’t stored.</div>
      </section>
    </div>
    {error && <div className="error-banner"><X size={17} />{error}<button onClick={() => setError('')} aria-label="Dismiss"><X size={16} /></button></div>}
    {matchResult && <section className="result card"><div className="result-top"><div><div className="eyebrow">SCAN RESULT</div><h2>{matchResult.found ? <><span className="status-dot" /> {username} {matchResult.matchCount > 1 ? `found ${matchResult.matchCount} times` : 'found'}</> : 'No confident match found'}</h2><p>{matchResult.found ? 'Red boxes mark the matching face(s) in your group photo.' : 'Try a clearer profile image or a group photo with visible faces.'}</p></div><span className={matchResult.found ? 'result-badge found' : 'result-badge'}>{matchResult.found ? `${matchResult.matchCount} MATCH${matchResult.matchCount > 1 ? 'ES' : ''}` : 'NO MATCH'}</span></div>
      <img className="result-image" src={`data:image/png;base64,${matchResult.annotatedImage}`} alt="Group photo with matching face outlined in red" /></section>}
    <footer><span>FACEFINDER <span className="footer-sep">/</span> PRIVATE BY DESIGN</span><span>AI-assisted visual matching</span></footer>
  </main>;
}
