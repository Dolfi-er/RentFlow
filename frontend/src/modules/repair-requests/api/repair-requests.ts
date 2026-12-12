import api from '@/services/axios'
import type {
  FacilityRepairs,
  RepairRequest,
  RepairRequestDraft,
  RepairRequestUpdate,
} from '../types'

function requestsPath(facilityId: string) {
  return `facilities/${encodeURIComponent(facilityId)}/repair-requests`
}

export async function fetchRepairRequests(facilityId: string, signal: AbortSignal) {
  const { data } = await api.get<FacilityRepairs>(requestsPath(facilityId), { signal })
  return data
}

export async function createRepairRequest(facilityId: string, draft: RepairRequestDraft) {
  const { data } = await api.post<RepairRequest>(requestsPath(facilityId), draft)
  return data
}

export async function updateRepairRequest(
  facilityId: string,
  requestId: string,
  update: RepairRequestUpdate,
) {
  const { data } = await api.patch<RepairRequest>(
    `${requestsPath(facilityId)}/${encodeURIComponent(requestId)}`,
    update,
  )
  return data
}
