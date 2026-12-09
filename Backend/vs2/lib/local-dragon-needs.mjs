import { manifest,loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { compileDragonNeeds } from './dragon-needs.mjs';
export const localDragonNeeds=compileDragonNeeds(manifest,loadCatalog);
