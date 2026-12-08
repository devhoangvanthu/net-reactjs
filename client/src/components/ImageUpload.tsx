import { useEffect, useMemo, useState } from 'react';
import {
  Frame,
  Image as ImageIcon,
  LoaderCircle,
  Snowflake,
  Sparkles,
  Sun,
} from 'lucide-react';
import { FilterOption, FrameFitMode, FrameInfo } from '../types/faceFinder';

type ImageUploadProps = {
  label: string;
  hint: string;
  file: File | null;
  onFile: (file: File | null) => void;
  icon: React.ReactNode;
  selectedFilter: FilterOption;
  processedUrl: string | null;
  isProcessing?: boolean;
  disabled?: boolean;
  onSelectFilter: (next: FilterOption) => void;
  frames: FrameInfo[];
  selectedFrame: string;
  frameFitMode: FrameFitMode;
  onSelectFrame: (frameName: string) => void;
  onChangeFitMode: (mode: FrameFitMode) => void;
};

const FILTER_ICONS: { value: FilterOption; label: string; icon: React.ReactNode }[] = [
  { value: 'none', label: 'Original', icon: <ImageIcon size={14} /> },
  { value: 'beautiskin', label: 'Beautiskin', icon: <Sparkles size={14} /> },
  { value: 'warm', label: 'Warm', icon: <Sun size={14} /> },
  { value: 'cold', label: 'Cold', icon: <Snowflake size={14} /> },
];

export function ImageUpload({
  label,
  hint,
  file,
  onFile,
  icon,
  selectedFilter,
  processedUrl,
  isProcessing = false,
  disabled = false,
  onSelectFilter,
  frames,
  selectedFrame,
  frameFitMode,
  onSelectFrame,
  onChangeFitMode,
}: ImageUploadProps) {
  const [dragging, setDragging] = useState(false);

  const rawUrl = useMemo(() => (file ? URL.createObjectURL(file) : null), [file]);
  useEffect(() => {
    return () => {
      if (rawUrl) URL.revokeObjectURL(rawUrl);
    };
  }, [rawUrl]);

  const hasEffect = selectedFilter !== 'none' || Boolean(selectedFrame);
  const activeSrc = hasEffect && processedUrl ? processedUrl : rawUrl;

  const filterText =
    selectedFilter === 'none'
      ? 'Original'
      : selectedFilter.charAt(0).toUpperCase() + selectedFilter.slice(1);
  const effectSummary = selectedFrame
    ? `${filterText} + ${selectedFrame}`
    : filterText;

  return (
    <div className="upload-block">
      <div className={`upload-card ${dragging ? 'dragging' : ''} ${file ? 'has-file' : ''}`}>
        <label
          className="upload-dropzone"
          onDragOver={e => {
            e.preventDefault();
            if (!disabled) setDragging(true);
          }}
          onDragLeave={() => setDragging(false)}
          onDrop={e => {
            e.preventDefault();
            setDragging(false);
            if (!disabled) {
              onFile(e.dataTransfer.files[0] ?? null);
            }
          }}
        >
          <input
            type="file"
            accept="image/*"
            disabled={disabled}
            onChange={e => {
              onFile(e.target.files?.[0] ?? null);
              e.currentTarget.value = '';
            }}
          />

          {activeSrc ? (
            <img className="upload-preview" src={activeSrc} alt={`${label} preview`} />
          ) : (
            <>
              <span className="upload-icon">{icon}</span>
              <span className="upload-label">{label}</span>
              <span className="upload-hint">{hint}</span>
            </>
          )}

          {file && (
            <div className="upload-meta-overlay">
              <span className="upload-label">{file.name}</span>
              <span className="upload-hint">
                {isProcessing ? (
                  <>
                    <LoaderCircle className="spin" size={13} /> Applying {effectSummary}…
                  </>
                ) : (
                  `${effectSummary} · Click to replace`
                )}
              </span>
            </div>
          )}
        </label>

        {file && (
          <div className="inline-filter-bar" role="group" aria-label="Quick photo filters">
            {FILTER_ICONS.map(item => {
              const isActive = selectedFilter === item.value;
              return (
                <button
                  key={item.value}
                  type="button"
                  className={`inline-filter-btn ${isActive ? 'active' : ''}`}
                  onClick={() => onSelectFilter(item.value)}
                  disabled={disabled || isProcessing}
                  title={item.label}
                  aria-label={item.label}
                  aria-pressed={isActive}
                >
                  {item.icon}
                  <span>{item.label}</span>
                </button>
              );
            })}
          </div>
        )}
      </div>

      {file && (
        <div className="frame-picker-bar">
          <label className="frame-select-wrap">
            <Frame size={15} />
            <select
              value={selectedFrame}
              onChange={e => onSelectFrame(e.target.value)}
              disabled={disabled || isProcessing}
              aria-label="Select photo frame"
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
              onChange={e => onChangeFitMode(e.target.value as FrameFitMode)}
              disabled={disabled || isProcessing}
              aria-label="Frame fit mode"
            >
              <option value="stretch">Stretch</option>
              <option value="cover">Cover</option>
            </select>
          )}
        </div>
      )}
    </div>
  );
}