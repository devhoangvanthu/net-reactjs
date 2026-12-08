import { useEffect, useState } from 'react';
import {
  Frame,
  Image as ImageIcon,
  LoaderCircle,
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
  MatchResult,
} from '../types/faceFinder';

type MatchResultCardProps = {
  username: string;
  result: MatchResult;
  frames: FrameInfo[];
  apiBase: string;
};

const FILTER_ICONS: { value: FilterOption; label: string; icon: React.ReactNode }[] = [
  { value: 'none', label: 'Original', icon: <ImageIcon size={14} /> },
  { value: 'beautiskin', label: 'Beautiskin', icon: <Sparkles size={14} /> },
  { value: 'warm', label: 'Warm', icon: <Sun size={14} /> },
  { value: 'cold', label: 'Cold', icon: <Snowflake size={14} /> },
];

function resolveAnnotatedImage(apiBase: string, value?: string, isBase64?: boolean): string | null {
    if (!value || !value.trim()) return null;
  const trimmed = value.trim();

  if (
    trimmed.startsWith('http://') ||
    trimmed.startsWith('https://') ||
    trimmed.startsWith('data:') ||
    trimmed.startsWith('blob:')
  ) {
    return trimmed;
  }

  if (isBase64 === true) {
    return `data:image/jpeg;base64,${trimmed}`;
  }

  // If it looks like a relative path, join with API base URL
  if (trimmed.startsWith('/') || trimmed.includes('/')) {
    const cleanBase = apiBase.replace(/\/+$/, '');
    const cleanPath = trimmed.startsWith('/') ? trimmed : `/${trimmed}`;
    return `${cleanBase}${cleanPath}`;
  }

  // Otherwise treat as raw base64 image bytes
  return `data:image/jpeg;base64,${trimmed}`;
}

export function MatchResultCard({ username, result, frames, apiBase }: MatchResultCardProps) {
  const [resultFilter, setResultFilter] = useState<FilterOption>('none');
  const [resultFrame, setResultFrame] = useState<string>('');
  const [resultFitMode, setResultFitMode] = useState<FrameFitMode>('stretch');
  const [processedUrl, setProcessedUrl] = useState<string | null>(null);
  const [isProcessing, setIsProcessing] = useState(false);
  const [effectError, setEffectError] = useState('');

  const baseSrc = result.annotatedImage 
  ? resolveAnnotatedImage(
    apiBase,
    result.annotatedImage,
    true
  )
  : ( 
        resolveAnnotatedImage(
            apiBase,
            result.annotatedImageUrl
        ) ||
        (result.annotatedImageBase64
            ? resolveAnnotatedImage(apiBase, result.annotatedImageBase64)
            : null
        )
  );

  useEffect(() => {
    return () => {
      if (processedUrl) URL.revokeObjectURL(processedUrl);
    };
  }, [processedUrl]);

  useEffect(() => {
    setResultFilter('none');
    setResultFrame('');
    setResultFitMode('stretch');
    setEffectError('');
    setProcessedUrl(prev => {
      if (prev) URL.revokeObjectURL(prev);
      return null;
    });
  }, [result]);

  async function applyResultEffect(
    nextFilter: FilterOption,
    nextFrame: string,
    nextFitMode: FrameFitMode
  ) {
    setResultFilter(nextFilter);
    setResultFrame(nextFrame);
    setResultFitMode(nextFitMode);
    setEffectError('');

    if (!baseSrc || (nextFilter === 'none' && !nextFrame)) {
      setProcessedUrl(prev => {
        if (prev) URL.revokeObjectURL(prev);
        return null;
      });
      return;
    }

    setIsProcessing(true);
    try {
      const imgResponse = await fetch(baseSrc);
      const imgBlob = await imgResponse.blob();
      const file = new File([imgBlob], 'result.jpg', { type: imgBlob.type || 'image/jpeg' });

      const form = new FormData();
      form.append('photo', file);
      form.append('fitMode', nextFitMode);
      if (nextFilter !== 'none') {
        form.append('filter', nextFilter);
        form.append('filterIntensity', '1');
      }

      const endpoint = nextFrame
        ? `${apiBase}/api/users/frames/${encodeURIComponent(nextFrame)}/apply`
        : `${apiBase}/api/users/filters/${nextFilter}`;

      const response = await fetch(endpoint, { method: 'POST', body: form });
      if (!response.ok) {
        const data: ApiError = await response.json().catch(() => ({}));
        throw new Error(errorMessage(data, response.status));
      }

      const outBlob = await response.blob();
      const outUrl = URL.createObjectURL(outBlob);
      setProcessedUrl(prev => {
        if (prev) URL.revokeObjectURL(prev);
        return outUrl;
      });
    } catch (e) {
      setEffectError(e instanceof Error ? e.message : 'Could not apply effect to result photo.');
    } finally {
      setIsProcessing(false);
    }
  }

  const isFound = result.found ?? result.matched ?? false;
  const matchCount = result.matchCount ?? 0;
  const displaySrc = processedUrl || baseSrc;

  return (
    <section className="card result-card">
      <div>
        <div className="eyebrow">SCAN RESULT</div>
        <h2>
          {isFound ? (
            <>
              <span className="status-dot" /> {username}{' '}
              {matchCount > 1 ? `found ${matchCount} times` : 'found'}
            </>
          ) : (
            'No confident match found'
          )}
        </h2>
        <p>
          {isFound
            ? 'Red boxes mark the matching face(s) in your group photo.'
            : 'Try a clearer profile image or a group photo with visible faces.'}
        </p>
      </div>

      {displaySrc && (
        <div className="result-media-wrap">
          <img className="upload-preview" src={displaySrc} alt="Scan result" />

          {isProcessing && (
            <div className="hint" style={{ marginTop: 8 }}>
              <LoaderCircle className="spin" size={14} /> Applying effect to result…
            </div>
          )}

          <div className="inline-filter-bar" role="group" aria-label="Result photo filters">
            {FILTER_ICONS.map(item => {
              const isActive = resultFilter === item.value;
              return (
                <button
                  key={item.value}
                  type="button"
                  className={`inline-filter-btn ${isActive ? 'active' : ''}`}
                  onClick={() => applyResultEffect(item.value, resultFrame, resultFitMode)}
                  disabled={isProcessing}
                >
                  {item.icon}
                  <span>{item.label}</span>
                </button>
              );
            })}
          </div>

          <div className="frame-picker-bar">
            <label className="frame-select-wrap">
              <Frame size={15} />
              <select
                value={resultFrame}
                onChange={e => applyResultEffect(resultFilter, e.target.value, resultFitMode)}
                disabled={isProcessing}
                aria-label="Select result photo frame"
              >
                <option value="">No frame</option>
                {frames.map(f => (
                  <option key={f.name} value={f.name}>
                    Frame: {f.name} ({f.width}×{f.height})
                  </option>
                ))}
              </select>
            </label>

            {resultFrame && (
              <select
                className="fit-mode-select"
                value={resultFitMode}
                onChange={e =>
                  applyResultEffect(resultFilter, resultFrame, e.target.value as FrameFitMode)
                }
                disabled={isProcessing}
                aria-label="Result frame fit mode"
              >
                <option value="stretch">Stretch</option>
                <option value="cover">Cover</option>
              </select>
            )}
          </div>

          {effectError && <div className="error-banner">{effectError}</div>}
        </div>
      )}
    </section>
  );
}