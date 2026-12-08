import { useEffect, useMemo, useState } from 'react';
import {
  Download,
  Eye,
  Frame,
  Image as ImageIcon,
  ImagePlus,
  LoaderCircle,
  Play,
  Smile,
  Snowflake,
  Sparkles,
  Sun,
} from 'lucide-react';
import {
  ApiError,
  errorMessage,
  FilterOption,
  FrameFitMode,
  FrameInfo,
} from '../types/faceFinder';

type HappyPeopleStudioProps = {
  apiBase: string;
  frames: FrameInfo[];
  disabled?: boolean;
  onError: (message: string) => void;
};

type PacePreset = 'slow' | 'relaxed' | 'lively';
type PreviewMode = 'animated' | 'original';

const FILTER_OPTIONS: { value: FilterOption; label: string; icon: React.ReactNode }[] = [
  { value: 'none', label: 'Original', icon: <ImageIcon size={14} /> },
  { value: 'beautiskin', label: 'Beautiskin', icon: <Sparkles size={14} /> },
  { value: 'warm', label: 'Warm', icon: <Sun size={14} /> },
  { value: 'cold', label: 'Cold', icon: <Snowflake size={14} /> },
];

const PACE_CONFIG: Record<
  PacePreset,
  { label: string; frameCount: number; frameDelayMs: number }
> = {
  slow: { label: 'Slow', frameCount: 24, frameDelayMs: 110 },
  relaxed: { label: 'Relaxed', frameCount: 20, frameDelayMs: 95 },
  lively: { label: 'Lively', frameCount: 16, frameDelayMs: 75 },
};

export function HappyPeopleStudio({
  apiBase,
  frames,
  disabled = false,
  onError,
}: HappyPeopleStudioProps) {
  const [photo, setPhoto] = useState<File | null>(null);
  const [dragging, setDragging] = useState(false);

  const [filter, setFilter] = useState<FilterOption>('none');
  const [selectedFrame, setSelectedFrame] = useState<string>('');
  const [frameFitMode, setFrameFitMode] = useState<FrameFitMode>('stretch');

  // Smile expression controls
  const [smileStrength, setSmileStrength] = useState<number>(0.9);
  const [openMouth, setOpenMouth] = useState<boolean>(true);
  const [showTeeth, setShowTeeth] = useState<boolean>(true);
  const [pace, setPace] = useState<PacePreset>('slow');

  const [animatedUrl, setAnimatedUrl] = useState<string | null>(null);
  const [previewMode, setPreviewMode] = useState<PreviewMode>('animated');
  const [isAnimating, setIsAnimating] = useState(false);

  const sourcePreviewUrl = useMemo(
    () => (photo ? URL.createObjectURL(photo) : null),
    [photo]
  );

  useEffect(() => {
    return () => {
      if (sourcePreviewUrl) URL.revokeObjectURL(sourcePreviewUrl);
    };
  }, [sourcePreviewUrl]);

  useEffect(() => {
    return () => {
      if (animatedUrl) URL.revokeObjectURL(animatedUrl);
    };
  }, [animatedUrl]);

  function clearAnimatedUrl() {
    setAnimatedUrl(prev => {
      if (prev) URL.revokeObjectURL(prev);
      return null;
    });
  }

  function handleFileChange(nextFile: File | null) {
    setPhoto(nextFile);
    setPreviewMode('animated');
    clearAnimatedUrl();
  }

  function applyPreset(preset: 'gentle' | 'open' | 'teeth') {
    if (preset === 'gentle') {
      setSmileStrength(0.6);
      setOpenMouth(false);
      setShowTeeth(false);
      setPace('slow');
    } else if (preset === 'open') {
      setSmileStrength(0.85);
      setOpenMouth(true);
      setShowTeeth(false);
      setPace('slow');
    } else {
      setSmileStrength(0.95);
      setOpenMouth(true);
      setShowTeeth(true);
      setPace('slow');
    }
  }

  async function handleMakeHappy() {
    if (!photo) {
      onError('Upload a photo first before clicking Make happy.');
      return;
    }

    setIsAnimating(true);
    onError('');

    const paceSettings = PACE_CONFIG[pace];
    const effectiveTeeth = openMouth && showTeeth;

    const form = new FormData();
    form.append('photo', photo);
    form.append('filter', filter);
    form.append('filterIntensity', '1');
    form.append('smileStrength', String(smileStrength));
    form.append('openMouth', String(openMouth));
    form.append('showTeeth', String(effectiveTeeth));
    form.append('frameCount', String(paceSettings.frameCount));
    form.append('frameDelayMs', String(paceSettings.frameDelayMs));

    if (selectedFrame) {
      form.append('frameName', selectedFrame);
      form.append('frameFitMode', frameFitMode);
    }

    try {
      const response = await fetch(`${apiBase}/api/users/animate-smile`, {
        method: 'POST',
        body: form,
      });

      if (!response.ok) {
        const data: ApiError = await response.json().catch(() => ({}));
        throw new Error(errorMessage(data, response.status));
      }

      const blob = await response.blob();
      const nextUrl = URL.createObjectURL(blob);
      clearAnimatedUrl();
      setAnimatedUrl(nextUrl);
      setPreviewMode('animated');
    } catch (e) {
      onError(
        e instanceof Error ? e.message : 'Could not animate smile for this photo.'
      );
    } finally {
      setIsAnimating(false);
    }
  }

  const busy = disabled || isAnimating;
  const activeStageSrc =
    previewMode === 'original' && sourcePreviewUrl
      ? sourcePreviewUrl
      : animatedUrl || sourcePreviewUrl;

  return (
    <section className="card happy-studio" aria-label="Happy people smile animation">
      <div className="happy-top-bar">
        <div className="card-heading">
          <div className="step happy-step">
            <Smile size={18} />
          </div>
          <div>
            <h2>Happy people</h2>
            <p>
              Detect faces first, then animate a slow open-mouth smile with subtle teeth reveal.
            </p>
          </div>
        </div>

        <div className="happy-presets" role="group" aria-label="Smile presets">
          <button
            type="button"
            className="preset-pill"
            onClick={() => applyPreset('gentle')}
            disabled={busy}
          >
            Gentle grin
          </button>
          <button
            type="button"
            className="preset-pill"
            onClick={() => applyPreset('open')}
            disabled={busy}
          >
            Open mouth
          </button>
          <button
            type="button"
            className="preset-pill active"
            onClick={() => applyPreset('teeth')}
            disabled={busy}
          >
            Open + Teeth
          </button>
        </div>
      </div>

      <div className="happy-grid">
        <div className="happy-left-col">
          <div
            className={`upload-card ${dragging ? 'dragging' : ''} ${
              photo ? 'has-file' : ''
            }`}
          >
            <label
              className="upload-dropzone"
              onDragOver={e => {
                e.preventDefault();
                if (!busy) setDragging(true);
              }}
              onDragLeave={() => setDragging(false)}
              onDrop={e => {
                e.preventDefault();
                setDragging(false);
                if (!busy) {
                  handleFileChange(e.dataTransfer.files[0] ?? null);
                }
              }}
            >
              <input
                type="file"
                accept="image/*"
                disabled={busy}
                onChange={e => {
                  handleFileChange(e.target.files?.[0] ?? null);
                  e.currentTarget.value = '';
                }}
              />

              {sourcePreviewUrl ? (
                <img
                  className="upload-preview"
                  src={sourcePreviewUrl}
                  alt="Source photo for smile animation"
                />
              ) : (
                <>
                  <span className="upload-icon">
                    <ImagePlus size={23} />
                  </span>
                  <span className="upload-label">Upload photo to animate</span>
                  <span className="upload-hint">
                    Solo or group photo · JPG, PNG
                  </span>
                </>
              )}

              {photo && (
                <div className="upload-meta-overlay">
                  <span className="upload-label">{photo.name}</span>
                  <span className="upload-hint">Click to replace photo</span>
                </div>
              )}
            </label>

            {photo && (
              <div
                className="inline-filter-bar"
                role="group"
                aria-label="Smile photo filters"
              >
                {FILTER_OPTIONS.map(item => {
                  const isActive = filter === item.value;
                  return (
                    <button
                      key={item.value}
                      type="button"
                      className={`inline-filter-btn ${isActive ? 'active' : ''}`}
                      onClick={() => setFilter(item.value)}
                      disabled={busy}
                    >
                      {item.icon}
                      <span>{item.label}</span>
                    </button>
                  );
                })}
              </div>
            )}
          </div>

          {photo && (
            <div className="frame-picker-bar">
              <label className="frame-select-wrap">
                <Frame size={15} />
                <select
                  value={selectedFrame}
                  onChange={e => setSelectedFrame(e.target.value)}
                  disabled={busy}
                  aria-label="Select frame for happy photo"
                >
                  <option value="">No frame</option>
                  {frames.map(f => (
                    <option key={f.name} value={f.name}>
                      Frame: {f.name} ({f.width}×{f.height})
                    </option>
                  ))}
                </select>
              </label>

              {selectedFrame && (
                <select
                  className="fit-mode-select"
                  value={frameFitMode}
                  onChange={e =>
                    setFrameFitMode(e.target.value as FrameFitMode)
                  }
                  disabled={busy}
                  aria-label="Frame fit mode"
                >
                  <option value="stretch">Stretch</option>
                  <option value="cover">Cover</option>
                </select>
              )}
            </div>
          )}

          <div className="happy-controls">
            <div className="happy-toggles-row">
              <label className={`happy-toggle ${openMouth ? 'checked' : ''}`}>
                <input
                  type="checkbox"
                  checked={openMouth}
                  onChange={e => {
                    const nextOpen = e.target.checked;
                    setOpenMouth(nextOpen);
                    if (!nextOpen) setShowTeeth(false);
                  }}
                  disabled={busy}
                />
                <span>Open mouth</span>
              </label>

              <label
                className={`happy-toggle ${
                  openMouth && showTeeth ? 'checked' : ''
                }`}
              >
                <input
                  type="checkbox"
                  checked={openMouth && showTeeth}
                  onChange={e => setShowTeeth(e.target.checked)}
                  disabled={busy || !openMouth}
                />
                <span>Show teeth</span>
              </label>
            </div>

            <div className="happy-pace-row">
              <span className="happy-mini-label">Animation pace</span>
              <div className="happy-pace-pills" role="group" aria-label="Animation pace">
                {(Object.keys(PACE_CONFIG) as PacePreset[]).map(key => (
                  <button
                    key={key}
                    type="button"
                    className={`pace-btn ${pace === key ? 'active' : ''}`}
                    onClick={() => setPace(key)}
                    disabled={busy}
                  >
                    {PACE_CONFIG[key].label}
                  </button>
                ))}
              </div>
            </div>

            <label className="smile-slider-wrap">
              <div className="smile-slider-label">
                <span>Smile intensity</span>
                <strong>{Math.round(smileStrength * 100)}%</strong>
              </div>
              <input
                type="range"
                min={0.2}
                max={1}
                step={0.05}
                value={smileStrength}
                onChange={e => setSmileStrength(Number(e.target.value))}
                disabled={busy}
              />
            </label>

            <button
              type="button"
              className="button happy-btn"
              onClick={handleMakeHappy}
              disabled={busy || !photo}
            >
              {isAnimating ? (
                <LoaderCircle className="spin" size={18} />
              ) : (
                <Smile size={18} />
              )}
              {isAnimating ? 'Animating smiles…' : 'Make happy'}
            </button>
          </div>
        </div>

        <div className="happy-preview-panel">
          <div className="happy-preview-header">
            <div>
              <span className="saved-frames-title">Smile Animation Stage</span>
              <span className="happy-badge" style={{ marginLeft: 8 }}>
                {animatedUrl
                  ? 'Ready'
                  : isAnimating
                    ? 'Rendering…'
                    : photo
                      ? 'Ready to animate'
                      : 'Waiting for photo'}
              </span>
            </div>

            {animatedUrl && (
              <div className="happy-stage-actions">
                <div className="stage-switch" role="group" aria-label="Preview toggle">
                  <button
                    type="button"
                    className={`stage-switch-btn ${
                      previewMode === 'animated' ? 'active' : ''
                    }`}
                    onClick={() => setPreviewMode('animated')}
                  >
                    <Play size={13} />
                    <span>Smile GIF</span>
                  </button>
                  <button
                    type="button"
                    className={`stage-switch-btn ${
                      previewMode === 'original' ? 'active' : ''
                    }`}
                    onClick={() => setPreviewMode('original')}
                  >
                    <Eye size={13} />
                    <span>Original</span>
                  </button>
                </div>

                <a
                  href={animatedUrl}
                  download="happy-people.gif"
                  className="button secondary compact-btn"
                >
                  <Download size={14} />
                  <span>GIF</span>
                </a>
              </div>
            )}
          </div>

          {activeStageSrc ? (
            <div className="happy-result-box">
              <img
                className="happy-result-img"
                src={activeStageSrc}
                alt={
                  previewMode === 'original'
                    ? 'Original uploaded photo'
                    : 'Animated smiling people GIF'
                }
              />
              <span className="happy-caption">
                {previewMode === 'original'
                  ? 'Viewing original uploaded photo'
                  : `${PACE_CONFIG[pace].label} loop · ${
                      openMouth
                        ? showTeeth
                          ? 'Open mouth + teeth'
                          : 'Open mouth'
                        : 'Gentle smile'
                    }`}
              </span>
            </div>
          ) : (
            <div className="happy-empty-state">
              <div className="happy-empty-icon">
                <Smile size={28} />
              </div>
              <strong>No animation generated yet</strong>
              <p>
                Upload a photo on the left, pick your smile options, and press{' '}
                <strong>Make happy</strong> to animate detected faces.
              </p>
            </div>
          )}
        </div>
      </div>
    </section>
  );
}