import { axiosClient } from '@/api/axiosClient';
import type { CallSession, IceServersResponse } from '@/types/call';

export const callApi = {
  async getIceServers(): Promise<IceServersResponse> {
    const response = await axiosClient.get<IceServersResponse>('/api/calls/ice-servers');
    return response.data;
  },

  async getCallById(callId: string): Promise<CallSession> {
    const response = await axiosClient.get<CallSession>(`/api/calls/${callId}`);
    return response.data;
  },
};
