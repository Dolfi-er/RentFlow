export type TFacility = {
  address: TAddress
  info: TFacilityInfo
  rentPrice: number
  rentStatus: string
  description: string
  applications: TApplication[]
}

export type TAddress = {
  address: string
  town: string
  street: string
  houseNumber: number
  entrance: number
  floor: number
}

export type TFacilityInfo = {
  square: number
  roomCount: number
  typeName: string
}

export type TApplication = {
  id: string
  documentRef: string
}
