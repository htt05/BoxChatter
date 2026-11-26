import { useQuery } from '@tanstack/react-query';
import { getHealthStatus } from '@/api/healthApi';

export function useHealthCheck() {
  return useQuery({
    queryKey: ['system-health'],
    queryFn: getHealthStatus,
    retry: false,
  });
}
