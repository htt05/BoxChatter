export interface HealthResponse {
  status: 'Healthy' | 'Unhealthy';
  database: 'Connected' | 'Disconnected';
  environment: string;
  timestampUtc: string;
}
