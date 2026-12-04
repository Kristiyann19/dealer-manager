import { InjectionToken } from '@angular/core';

// UI rollout only. Keep auction APIs, calculations and stored data intact.
export const CANDIDATE_AUCTIONS_ENABLED = new InjectionToken<boolean>(
  'CANDIDATE_AUCTIONS_ENABLED',
  { providedIn: 'root', factory: () => false },
);
