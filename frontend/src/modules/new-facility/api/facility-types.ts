import api from '@/services/axios'
import type { TFacilityType } from '../types'

export async function fetchFacilityTypes(): Promise<TFacilityType[]> {
  const { data } = await api.get<TFacilityType[]>('facilities/types')
  return data
}
