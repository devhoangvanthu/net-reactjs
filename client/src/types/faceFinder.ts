export type FilterOption = 'none' | 'beautiskin' | 'warm' | 'cold';
export type FrameFitMode = 'stretch' | 'cover';

export type FrameInfo = {
  name: string;
  fileName: string;
  width: number;
  height: number;
  sizeBytes: number;
  updatedAt: string;
};

export type CreateFramePayload = {
  name: string;
  width: number;
  height: number;
  borderThickness: number;
  bottomExtraPadding: number;
  innerCornerRadius: number;
  outerColorHex: string;
  innerAccentHex: string;
  accentThickness: number;
};

export type MatchResult = {
  found: boolean;
  matchCount: number;
  matched?: boolean;
  confidence?: number;
  message?: string;
  annotatedImageUrl?: string;
  annotatedImageBase64?: string;
  annotatedImage?: string;
};

export type ApiError = {
  error?: string;
  message?: string;
  title?: string;
};

export function errorMessage(data: ApiError, status: number): string {
  return data.error || data.message || data.title || `Request failed with status ${status}`;
}