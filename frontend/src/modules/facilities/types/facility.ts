export type TFacility = {
  id: string
  address: string
  town: string
  street: string
  houseNumber: number
  floor: number
  square: number
  rentPrice: number
  rentStatus: string
  description: string
  applications: TApplication[]
}

export type TApplication = {
  id: string
  documentRef: string
}
