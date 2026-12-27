export type DatabaseAvailability = 'available' | 'unavailable' | 'unknown';

export interface HealthHttpResult {
  reachable: boolean;
  status: number;
  body: unknown;
}

export interface HealthSnapshot {
  checked: boolean;
  checking: boolean;
  healthy: boolean;
  backendAvailable: boolean;
  databaseAvailable: boolean;
  databaseStatus: DatabaseAvailability;
  summary: string;
}

export const INITIAL_HEALTH_SNAPSHOT: HealthSnapshot = {
  checked: false,
  checking: false,
  healthy: false,
  backendAvailable: false,
  databaseAvailable: false,
  databaseStatus: 'unknown',
  summary: 'Aún no se ha verificado el servicio backend.',
};
