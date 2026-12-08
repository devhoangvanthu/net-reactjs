import { useCallback, useEffect, useState } from 'react';
import {
  Camera,
  Check,
  ChevronRight,
  CircleUserRound,
  Frame,
  ImagePlus,
  LoaderCircle,
  ScanFace,
  ShieldCheck,
  Smile,
  Sparkles,
  Users,
  Wand2,
  X,
} from 'lucide-react';
import { FrameStudio } from './components/FrameStudio';
import { HappyPeopleStudio } from './components/HappyPeopleStudio';
import { ImageUpload } from './components/ImageUpload';
import { MatchResultCard } from './components/MatchResultCard';
import {
  ApiError,
  CreateFramePayload,
  errorMessage,
  FilterOption,
  FrameFitMode,
  FrameInfo,
  MatchResult,
} from './types/faceFinder';

import './styles/faceFinder.css';

type ActiveTab = 'frames' | 'utilities' | 'happy';

const API = import.meta.env.VITE_API_URL ?? 'http://localhost:5000';
const DEFAULT_INTENSITY = 1.0;

export default function App() {
  const [activeTab, setActiveTab] = useState<ActiveTab>('utilities');

  const [username, setUsername] = useState('');
  const [profilePhoto, setProfilePhoto] = useState<File | null>(null);
  const [groupPhoto, setGroupPhoto] = useState<File | null>(null);

  // Saved frame templates
  const [frames, setFrames] = useState<FrameInfo[]>([]);
  const [loadingFrames, setLoadingFrames] = useState(false);
  const [creatingFrame, setCreatingFrame] = useState(false);
  const [frameNotice, setFrameNotice] = useState('');

  // Independent filter, frame, and fit mode per upload photo
  const [profileFilter, setProfileFilter] = useState<FilterOption>('none');
  const [profileFrame, setProfileFrame] = useState<string>('');
  const [profileFitMode, setProfileFitMode] = useState<FrameFitMode>('stretch');
  const [profileProcessedUrl, setProfileProcessedUrl] = useState<string | null>(null);
  const [processingProfile, setProcessingProfile] = useState(false);

  const [groupFilter, setGroupFilter] = useState<FilterOption>('none');
  const [groupFrame, setGroupFrame] = useState<string>('');
  const [groupFitMode, setGroupFitMode] = useState<FrameFitMode>('stretch');
  const [groupProcessedUrl, setGroupProcessedUrl] = useState<string | null>(null);
  const [processingGroup, setProcessingGroup] = useState(false);

  const [profileResult, setProfileResult] = useState<string | null>(null);
  const [matchResult, setMatchResult] = useState<MatchResult | null>(null);
  const [busy, setBusy] = useState<'profile' | 'match' | null>(null);
  const [error, setError] = useState('');

  const fetchFrames = useCallback(async () => {
    setLoadingFrames(true);
    try {
      const response = await fetch(`${API}/api/users/frames`);
      if (!response.ok) return;
      const data = await response.json();
      if (Array.isArray(data.frames)) {
        setFrames(data.frames);
      }
    } catch {
      // Ignore transient network errors when listing frames
    } finally {
      setLoadingFrames(false);
    }
  }, []);

  useEffect(() => {
    fetchFrames();
  }, [fetchFrames]);

  useEffect(() => {
    return () => {
      if (profileProcessedUrl) URL.revokeObjectURL(profileProcessedUrl);
    };
  }, [profileProcessedUrl]);

  useEffect(() => {
    return () => {
      if (groupProcessedUrl) URL.revokeObjectURL(groupProcessedUrl);
    };
  }, [groupProcessedUrl]);

  function clearProfileProcessedUrl() {
    setProfileProcessedUrl(prev => {
      if (prev) URL.revokeObjectURL(prev);
      return null;
    });
  }

  function clearGroupProcessedUrl() {
    setGroupProcessedUrl(prev => {
      if (prev) URL.revokeObjectURL(prev);
      return null;
    });
  }

  async function requestProcessedUrl(
    file: File,
    targetFilter: FilterOption,
    targetFrame: string,
    fitMode: FrameFitMode
  ): Promise<string> {
    const form = new FormData();
    form.append('photo', file);
    form.append('fitMode', fitMode);
    if (targetFilter !== 'none') {
      form.append('filter', targetFilter);
      form.append('filterIntensity', String(DEFAULT_INTENSITY));
    }

    const endpoint = targetFrame
      ? `${API}/api/users/frames/${encodeURIComponent(targetFrame)}/apply`
      : `${API}/api/users/filters/${targetFilter}`;

    const response = await fetch(endpoint, {
      method: 'POST',
      body: form,
    });

    if (!response.ok) {
      const data: ApiError = await response.json().catch(() => ({}));
      throw new Error(errorMessage(data, response.status));
    }

    const blob = await response.blob();
    return URL.createObjectURL(blob);
  }

  async function handleProfileEffectChange(
    nextFilter: FilterOption,
    nextFrame: string,
    nextFitMode: FrameFitMode,
    fileOverride?: File | null
  ) {
    const targetFile = fileOverride !== undefined ? fileOverride : profilePhoto;
    setProfileFilter(nextFilter);
    setProfileFrame(nextFrame);
    setProfileFitMode(nextFitMode);

    if (!targetFile || (nextFilter === 'none' && !nextFrame)) {
      clearProfileProcessedUrl();
      return;
    }

    setError('');
    setProcessingProfile(true);
    try {
      const url = await requestProcessedUrl(targetFile, nextFilter, nextFrame, nextFitMode);
      clearProfileProcessedUrl();
      setProfileProcessedUrl(url);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not process profile photo.');
    } finally {
      setProcessingProfile(false);
    }
  }

  async function handleGroupEffectChange(
    nextFilter: FilterOption,
    nextFrame: string,
    nextFitMode: FrameFitMode,
    fileOverride?: File | null
  ) {
    const targetFile = fileOverride !== undefined ? fileOverride : groupPhoto;
    setGroupFilter(nextFilter);
    setGroupFrame(nextFrame);
    setGroupFitMode(nextFitMode);

    if (!targetFile || (nextFilter === 'none' && !nextFrame)) {
      clearGroupProcessedUrl();
      return;
    }

    setError('');
    setProcessingGroup(true);
    try {
      const url = await requestProcessedUrl(targetFile, nextFilter, nextFrame, nextFitMode);
      clearGroupProcessedUrl();
      setGroupProcessedUrl(url);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not process group photo.');
    } finally {
      setProcessingGroup(false);
    }
  }

  async function handleSelectFrameFromStudio(nextFrame: string) {
    setFrameNotice(nextFrame ? `Frame "${nextFrame}" ready to apply.` : 'Frame cleared.');
    await fetchFrames();
  }

  async function handleCreateFrame(payload: CreateFramePayload): Promise<boolean> {
    setCreatingFrame(true);
    setError('');
    setFrameNotice('');
    try {
      const response = await fetch(`${API}/api/users/frames`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
      });
      const data = await response.json().catch(() => ({}));
      if (!response.ok) {
        throw new Error(errorMessage(data, response.status));
      }

      await fetchFrames();
      const createdName: string | undefined = data?.name;
      if (createdName) {
        setFrameNotice(`Created frame "${createdName}". Select it on any photo in Photo utilities.`);
      }
      return true;
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not create frame.');
      return false;
    } finally {
      setCreatingFrame(false);
    }
  }

  async function submitProfile() {
    if (!username.trim() || !profilePhoto) {
      setError('Enter a username and choose a profile photo first.');
      return;
    }
    setBusy('profile');
    setError('');
    setProfileResult(null);

    const form = new FormData();
    form.append('username', username);
    form.append('photo', profilePhoto);
    form.append('filter', profileFilter);
    form.append('filterIntensity', String(DEFAULT_INTENSITY));
    if (profileFrame) {
      form.append('frameName', profileFrame);
      form.append('frameFitMode', profileFitMode);
    }

    try {
      const response = await fetch(`${API}/api/users/recognize`, { method: 'POST', body: form });
      const data = await response.json();
      if (!response.ok) throw new Error(errorMessage(data, response.status));
      setProfileResult(`${data.username} · ${data.faceCount} face detected`);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not recognize this profile photo.');
    } finally {
      setBusy(null);
    }
  }

  async function submitMatch() {
    if (!username.trim() || !profilePhoto || !groupPhoto) {
      setError('Enter a username and choose both photos first.');
      return;
    }
    setBusy('match');
    setError('');
    setMatchResult(null);

    const form = new FormData();
    form.append('username', username);
    form.append('profilePhoto', profilePhoto);
    form.append('groupPhoto', groupPhoto);
    form.append('filter', groupFilter);
    form.append('filterIntensity', String(DEFAULT_INTENSITY));
    if (groupFrame) {
      form.append('frameName', groupFrame);
      form.append('frameFitMode', groupFitMode);
    }

    try {
      const response = await fetch(`${API}/api/users/locate`, { method: 'POST', body: form });
      const data = await response.json();
      if (!response.ok) throw new Error(errorMessage(data, response.status));
      setMatchResult(data);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not scan the group photo.');
    } finally {
      setBusy(null);
    }
  }

  const anyBusy = busy !== null || processingProfile || processingGroup;
  const activeStudioHighlight = profileFrame || groupFrame || '';

  return (
    <main className="page-shell">
      <header className="topbar">
        <a className="brand" href="#">
          <span className="brand-mark">
            <ScanFace size={21} />
          </span>
          face<span>finder</span>
        </a>

        <nav className="tabs-bar" role="tablist" aria-label="Workspace sections">
          <button
            type="button"
            role="tab"
            aria-selected={activeTab === 'frames'}
            className={`tab-btn ${activeTab === 'frames' ? 'active' : ''}`}
            onClick={() => setActiveTab('frames')}
          >
            <Frame size={16} />
            <span>Frames management</span>
            <span className="tab-count">{frames.length}</span>
          </button>

          <button
            type="button"
            role="tab"
            aria-selected={activeTab === 'utilities'}
            className={`tab-btn ${activeTab === 'utilities' ? 'active' : ''}`}
            onClick={() => setActiveTab('utilities')}
          >
            <Wand2 size={16} />
            <span>Photo utilities</span>
          </button>

          <button
            type="button"
            role="tab"
            aria-selected={activeTab === 'happy'}
            className={`tab-btn ${activeTab === 'happy' ? 'active' : ''}`}
            onClick={() => setActiveTab('happy')}
          >
            <Smile size={16} />
            <span>Happy people</span>
          </button>
        </nav>

        <span className="privacy">
          <ShieldCheck size={15} /> Photos processed locally
        </span>
      </header>

      <section className="intro">
        <div className="eyebrow">
          <Sparkles size={14} /> SMART FACE MATCHING & PHOTO STUDIO
        </div>
        <h1>
          Find your person
          <br />
          in a <span>crowd.</span>
        </h1>
        <p>
          Manage custom frames, apply independent filters or frames to each photo, find matching
          faces, or make everyone smile.
        </p>
      </section>

      {frameNotice && (
        <div className="info-banner">
          <Check size={16} />
          <span>{frameNotice}</span>
          <button type="button" onClick={() => setFrameNotice('')} aria-label="Dismiss notice">
            <X size={15} />
          </button>
        </div>
      )}

      {error && (
        <div className="error-banner">
          <X size={17} />
          <span>{error}</span>
          <button type="button" onClick={() => setError('')} aria-label="Dismiss error">
            <X size={16} />
          </button>
        </div>
      )}

      {activeTab === 'frames' && (
        <FrameStudio
          frames={frames}
          selectedFrame={activeStudioHighlight}
          isLoadingFrames={loadingFrames}
          isCreatingFrame={creatingFrame}
          onRefreshFrames={fetchFrames}
          onCreateFrame={handleCreateFrame}
          onSelectFrame={handleSelectFrameFromStudio}
        />
      )}

      {activeTab === 'utilities' && (
        <>
          <div className="workspace">
            <section className="card setup-card">
              <div className="card-heading">
                <div className="step">01</div>
                <div>
                  <h2>Set up a profile</h2>
                  <p>Choose the person you want to find.</p>
                </div>
              </div>

              <label className="field-label" htmlFor="username">
                USERNAME
              </label>
              <div className="input-wrap">
                <CircleUserRound size={18} />
                <input
                  id="username"
                  value={username}
                  onChange={e => setUsername(e.target.value)}
                  placeholder="e.g. Alex Morgan"
                />
              </div>

              <ImageUpload
                label="Upload profile photo"
                hint="A clear photo with one face · JPG, PNG"
                file={profilePhoto}
                onFile={file => {
                  setProfilePhoto(file);
                  handleProfileEffectChange(profileFilter, profileFrame, profileFitMode, file);
                }}
                icon={<ImagePlus size={23} />}
                selectedFilter={profileFilter}
                processedUrl={profileProcessedUrl}
                isProcessing={processingProfile}
                disabled={anyBusy}
                onSelectFilter={next =>
                  handleProfileEffectChange(next, profileFrame, profileFitMode)
                }
                frames={frames}
                selectedFrame={profileFrame}
                frameFitMode={profileFitMode}
                onSelectFrame={next =>
                  handleProfileEffectChange(profileFilter, next, profileFitMode)
                }
                onChangeFitMode={next =>
                  handleProfileEffectChange(profileFilter, profileFrame, next)
                }
              />

              <button className="button secondary" onClick={submitProfile} disabled={anyBusy}>
                {busy === 'profile' ? (
                  <LoaderCircle className="spin" size={17} />
                ) : (
                  <ScanFace size={17} />
                )}
                {busy === 'profile' ? 'Checking photo…' : 'Recognize profile'}
                <ChevronRight size={16} />
              </button>

              {profileResult && (
                <div className="success-note">
                  <Check size={16} /> {profileResult}
                </div>
              )}
            </section>

            <div className="connector">
              <span>
                <ChevronRight size={20} />
              </span>
            </div>

            <section className="card find-card">
              <div className="card-heading">
                <div className="step">02</div>
                <div>
                  <h2>Find in a crowd</h2>
                  <p>Upload a group photo to find a match.</p>
                </div>
              </div>

              <ImageUpload
                label="Upload group photo"
                hint="Include several people · JPG, PNG"
                file={groupPhoto}
                onFile={file => {
                  setGroupPhoto(file);
                  handleGroupEffectChange(groupFilter, groupFrame, groupFitMode, file);
                }}
                icon={<Users size={23} />}
                selectedFilter={groupFilter}
                processedUrl={groupProcessedUrl}
                isProcessing={processingGroup}
                disabled={anyBusy}
                onSelectFilter={next => handleGroupEffectChange(next, groupFrame, groupFitMode)}
                frames={frames}
                selectedFrame={groupFrame}
                frameFitMode={groupFitMode}
                onSelectFrame={next => handleGroupEffectChange(groupFilter, next, groupFitMode)}
                onChangeFitMode={next => handleGroupEffectChange(groupFilter, groupFrame, next)}
              />

              <button className="button primary" onClick={submitMatch} disabled={anyBusy}>
                {busy === 'match' ? (
                  <LoaderCircle className="spin" size={17} />
                ) : (
                  <Camera size={17} />
                )}
                {busy === 'match' ? 'Scanning photo…' : 'Find this person'}
                <ChevronRight size={16} />
              </button>

              <div className="hint">
                <ShieldCheck size={15} /> Images are analyzed in memory and aren’t stored.
              </div>
            </section>
          </div>

          {matchResult && (
            <MatchResultCard
              username={username}
              result={matchResult}
              frames={frames}
              apiBase={API}
            />
          )}
        </>
      )}

      {activeTab === 'happy' && (
        <HappyPeopleStudio
          apiBase={API}
          frames={frames}
          disabled={anyBusy}
          onError={setError}
        />
      )}

      <footer>
        <span>
          FACEFINDER <span className="footer-sep">/</span> PRIVATE BY DESIGN
        </span>
        <span>AI-assisted visual matching</span>
      </footer>
    </main>
  );
}