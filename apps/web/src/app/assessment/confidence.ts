import type { Confidence } from '../api-contracts';

export const confidenceLevels: Confidence[] = ['guessing', 'fairlySure', 'certain'];
export const confidenceWords: Record<Confidence, string> = {
  guessing: 'Guessing',
  fairlySure: 'Fairly sure',
  certain: 'Certain',
};
