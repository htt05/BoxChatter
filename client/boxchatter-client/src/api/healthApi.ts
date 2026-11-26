import axios from 'axios';
import { axiosClient } from '@/api/axiosClient';
import type { HealthResponse } from '@/types/health';

export async function getHealthStatus(): Promise<HealthResponse> {
  try {
    const response = await axiosClient.get<HealthResponse>('/health');
    return response.data;
  } catch (error) {
    if (axios.isAxiosError<HealthResponse>(error) && error.response?.status === 503 && error.response.data) {
      return error.response.data;
    }
    throw error;
  }
}
