import type { TImageItem } from './image-item.type'

export type TFacilityForm = {
  address: string
  latitude?: number
  longitude?: number
  roomCoumt: number
  price: number
  phone: string
  images: TImageItem[]
  description: string
}
