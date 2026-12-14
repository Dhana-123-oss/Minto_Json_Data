import type { QualityState } from '../packing/components/PackingChecklist';

export const orderTransitions: Record<string, string> = {
  Placed: 'Picking',
  Picking: 'Picked',
  Picked: 'Packed',
  Packed: 'ReadyForPickup',
};

export const emptyQuality: QualityState = {
  freshnessPassed: false,
  damageFree: false,
  packingComplete: false,
  confirmedWeight: '',
  photoData: '',
};
