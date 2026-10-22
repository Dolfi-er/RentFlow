import type { TAddressForm } from './address-input.type'
import type { TImageItem } from './image-item.type'

export type TFacilityForm = {
  address: TAddressForm
  typeId: string
  square: number
  roomCount: number
  price: number
  description: string
  images: TImageItem[]
}
