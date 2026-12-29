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

  async getPendingIncomingCall(): Promise<CallSession | null> {
    const response = await axiosClient.get<CallSession | undefined>('/api/calls/incoming');
    if (response.status === 204 || !response.data) {
      return null;
    }
    return response.data;
  },

  async rejectCall(callId: string): Promise<CallSession> {
    const response = await axiosClient.post<CallSession>(`/api/calls/${callId}/reject`);
    return response.data;
  },

  async endCall(callId: string): Promise<CallSession> {
    const response = await axiosClient.post<CallSession>(`/api/calls/${callId}/end`);
    return response.data;
  },
};
