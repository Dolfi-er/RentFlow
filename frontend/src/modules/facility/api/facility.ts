import api from '@/services/axios'
import type { TFacility } from '../types'

export async function fetchFacility(id: string): Promise<TFacility> {
  const { data } = await api.get(`facilities/facility/${id}`)
  return {
    address: {
      address: `г. ${data.town}, ${data.street}, ${data.houseNumber}`,
      town: data.town,
      street: data.street,
      houseNumber: data.houseNumber,
      entrance: data.entrance,
      floor: data.floor,
    },
    info: {
      typeName: data.typeName,
      square: data.square,
      roomCount: data.roomCount,
    },
    rentPrice: data.rentPrice,
    rentStatus: data.rentStatus,
    description: data.description,
    applications: data.applications,
  }
}

export async function createInvitationToken(id: string): Promise<string> {
  const { data } = await api.post<{ token: string }>(`facilities/${id}/invitations`)
  return data.token
}
