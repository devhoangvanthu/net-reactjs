import { useEffect, useMemo, useState } from 'react';
import {
  Download,
  Frame,
  Image as ImageIcon,
  ImagePlus,
  LoaderCircle,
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

const FILTER_OPTIONS: { value: FilterOption; label: string; icon: React.ReactNode }[] = [
  { value: 'none', label: 'Original', icon: <ImageIcon size={14} /> },
  { value: 'beautiskin', label: 'Beautiskin', icon: <Sparkles size={14} /> },
  { value: 'warm', label: 'Warm', icon: <Sun size={14} /> },
  { value: 'cold', label: 'Cold', icon: <Snowflake size={14} /> },
];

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
  const [smileStrength, setSmileStrength] = useState<number>(0.85);

  const [animatedUrl, setAnimatedUrl] = useState<string | null>(null);
  const [isAnimating, setIsAnimating] = useState(false);

  const sourcePreviewUrl = useMemo(() => (photo ? URL.createObjectURL(photo) : null), [photo]);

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
    clearAnimatedUrl();
  }

  async function handleMakeHappy() {
    if (!photo) {
      onError('Upload a photo first before clicking Make happy.');
      return;
    }

    setIsAnimating(true);
    onError('');

    const form = new FormData();
    form.append('photo', photo);
    form.append('filter', filter);
    form.append('filterIntensity', '1');
    form.append('smileStrength', String(smileStrength));
    form.append('frameCount', '12');
    form.append('frameDelayMs', '80');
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
    } catch (e) {
      onError(e instanceof Error ? e.message : 'Could not animate smile for this photo.');
    } finally {
      setIsAnimating(false);
    }
  }

  const busy = disabled || isAnimating;

  return (
    <section className="card happy-studio" aria-label="Happy people smile animation">
      <div className="frame-studio-header">
        <div className="card-heading">
          <div className="step happy-step">
            <Smile size={18} />
          </div>
          <div>
            <h2>Happy people</h2>
            <p>
              Upload a portrait or group photo and generate a lively smile animation for everyone
              in the frame.
            </p>
          </div>
        </div>

        {animatedUrl && (
          <a
            href={animatedUrl}
            download="happy-people.gif"
            className="button secondary compact-btn"
          >
            <Download size={15} />
            Download GIF
          </a>
        )}
      </div>

      <div className="happy-grid">
        <div className="happy-left-col">
          <div className={`upload-card ${dragging ? 'dragging' : ''} ${photo ? 'has-file' : ''}`}>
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
                  <span className="upload-hint">Solo or group photo · JPG, PNG</span>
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
              <div className="inline-filter-bar" role="group" aria-label="Smile photo filters">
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
                  onChange={e => setFrameFitMode(e.target.value as FrameFitMode)}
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
              {isAnimating ? 'Making everyone smile…' : 'Make happy'}
            </button>
          </div>
        </div>

        <div className="happy-preview-panel">
          <div className="happy-preview-header">
            <span className="saved-frames-title">Animated Smile Output</span>
            <span className="happy-badge">
              {animatedUrl ? 'Ready' : isAnimating ? 'Rendering…' : 'Waiting for photo'}
            </span>
          </div>

          {animatedUrl ? (
            <div className="happy-result-box">
              <img
                className="happy-result-img"
                src={animatedUrl}
                alt="Animated smiling people"
              />
              <span className="happy-caption">
                Looping animation generated via <code>/api/users/animate-smile</code>
              </span>
            </div>
          ) : (
            <div className="happy-empty-state">
              <div className="happy-empty-icon">
                <Smile size={28} />
              </div>
              <strong>No animation generated yet</strong>
              <p>
                Upload a photo on the left and press <strong>Make happy</strong> to create the
                animated smile preview.
              </p>
            </div>
          )}
        </div>
      </div>
    </section>
  );
}