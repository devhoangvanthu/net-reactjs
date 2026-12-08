import { useState } from 'react';
import { Check, Frame, LoaderCircle, Plus, RefreshCw } from 'lucide-react';
import { CreateFramePayload, FrameInfo } from '../types/faceFinder';

type FrameStudioProps = {
  frames: FrameInfo[];
  selectedFrame: string;
  isLoadingFrames: boolean;
  isCreatingFrame: boolean;
  onRefreshFrames: () => Promise<void>;
  onCreateFrame: (payload: CreateFramePayload) => Promise<boolean>;
  onSelectFrame: (frameName: string) => void;
};

const INITIAL_FORM: CreateFramePayload = {
  name: '',
  width: 1200,
  height: 1200,
  borderThickness: 72,
  bottomExtraPadding: 0,
  innerCornerRadius: 20,
  outerColorHex: '#faf7f2',
  innerAccentHex: '#c59b27',
  accentThickness: 4,
};

export function FrameStudio({
  frames,
  selectedFrame,
  isLoadingFrames,
  isCreatingFrame,
  onRefreshFrames,
  onCreateFrame,
  onSelectFrame,
}: FrameStudioProps) {
  const [form, setForm] = useState<CreateFramePayload>(INITIAL_FORM);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!form.name.trim()) return;
    const ok = await onCreateFrame({
      ...form,
      name: form.name.trim(),
    });
    if (ok) {
      setForm(prev => ({
        ...prev,
        name: '',
      }));
    }
  }

  return (
    <section className="card frame-studio" aria-label="Frames management">
      <div className="frame-studio-header">
        <div className="card-heading">
          <div className="step">
            <Frame size={17} />
          </div>
          <div>
            <h2>Frames management</h2>
            <p>
              Create custom frame templates stored in the <code>frames</code> folder and choose
              which frame is active for photo utilities.
            </p>
          </div>
        </div>

        <button
          type="button"
          className="button secondary compact-btn"
          onClick={onRefreshFrames}
          disabled={isLoadingFrames || isCreatingFrame}
        >
          <RefreshCw className={isLoadingFrames ? 'spin' : ''} size={15} />
          Refresh list
        </button>
      </div>

      <div className="frame-studio-grid">
        <form className="frame-form" onSubmit={handleSubmit}>
          <div className="frame-form-row">
            <label className="frame-field">
              <span>Frame Name</span>
              <input
                type="text"
                required
                placeholder="e.g. gold-classic or tim-mong-mo"
                value={form.name}
                onChange={e => setForm({ ...form, name: e.target.value })}
              />
            </label>

            <label className="frame-field">
              <span>Border (px)</span>
              <input
                type="number"
                min={8}
                max={500}
                value={form.borderThickness}
                onChange={e =>
                  setForm({ ...form, borderThickness: Number(e.target.value) || 64 })
                }
              />
            </label>
          </div>

          <div className="frame-form-row three-col">
            <label className="frame-field">
              <span>Width</span>
              <input
                type="number"
                min={128}
                max={4096}
                value={form.width}
                onChange={e => setForm({ ...form, width: Number(e.target.value) || 1200 })}
              />
            </label>

            <label className="frame-field">
              <span>Height</span>
              <input
                type="number"
                min={128}
                max={4096}
                value={form.height}
                onChange={e => setForm({ ...form, height: Number(e.target.value) || 1200 })}
              />
            </label>

            <label className="frame-field">
              <span>Corner Radius</span>
              <input
                type="number"
                min={0}
                max={300}
                value={form.innerCornerRadius}
                onChange={e =>
                  setForm({ ...form, innerCornerRadius: Number(e.target.value) || 0 })
                }
              />
            </label>
          </div>

          <div className="frame-form-row three-col">
            <label className="frame-field">
              <span>Frame Color</span>
              <div className="color-picker-wrap">
                <input
                  type="color"
                  value={form.outerColorHex}
                  onChange={e => setForm({ ...form, outerColorHex: e.target.value })}
                />
                <span>{form.outerColorHex}</span>
              </div>
            </label>

            <label className="frame-field">
              <span>Accent Color</span>
              <div className="color-picker-wrap">
                <input
                  type="color"
                  value={form.innerAccentHex}
                  onChange={e => setForm({ ...form, innerAccentHex: e.target.value })}
                />
                <span>{form.innerAccentHex}</span>
              </div>
            </label>

            <label className="frame-field">
              <span>Accent Width</span>
              <input
                type="number"
                min={0}
                max={24}
                value={form.accentThickness}
                onChange={e =>
                  setForm({ ...form, accentThickness: Number(e.target.value) || 0 })
                }
              />
            </label>
          </div>

          <button
            type="submit"
            className="button primary"
            disabled={isCreatingFrame || !form.name.trim()}
          >
            {isCreatingFrame ? (
              <LoaderCircle className="spin" size={17} />
            ) : (
              <Plus size={17} />
            )}
            {isCreatingFrame ? 'Creating frame…' : 'Create & Save Frame'}
          </button>
        </form>

        <div className="saved-frames-panel">
          <div className="saved-frames-title-row">
            <span className="saved-frames-title">Saved Frames ({frames.length})</span>
            <span className="saved-frames-active-badge">
              Active: {selectedFrame || 'None'}
            </span>
          </div>

          {frames.length === 0 ? (
            <div className="saved-frames-empty">
              No frames in the <code>frames</code> folder yet. Create one on the left to use it in{' '}
              <strong>Photo utilities</strong>.
            </div>
          ) : (
            <div className="saved-frames-list">
              <button
                type="button"
                className={`saved-frame-chip ${selectedFrame === '' ? 'active' : ''}`}
                onClick={() => onSelectFrame('')}
              >
                <span className="chip-top">
                  <span>No Frame</span>
                  {selectedFrame === '' && <Check size={14} />}
                </span>
                <small>Original edges</small>
              </button>

              {frames.map(item => {
                const isSelected = selectedFrame === item.name;
                return (
                  <button
                    key={item.name}
                    type="button"
                    className={`saved-frame-chip ${isSelected ? 'active' : ''}`}
                    onClick={() => onSelectFrame(item.name)}
                  >
                    <span className="chip-top">
                      <span>{item.name}</span>
                      {isSelected && <Check size={14} />}
                    </span>
                    <small>
                      {item.width}×{item.height}
                    </small>
                  </button>
                );
              })}
            </div>
          )}
        </div>
      </div>
    </section>
  );
}