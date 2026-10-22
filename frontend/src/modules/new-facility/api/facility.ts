import api from '@/services/axios'
import type { TAddressForm, TFacilityForm } from '../types'

function checkAddress(addressForm: TAddressForm): boolean {
  const { town, street, entrance, floor, houseNumber } = addressForm
  if (!town || !street || !entrance || !floor || !houseNumber) {
    return false
  }

  return true
}

function checkForm(form: TFacilityForm): boolean {
  const { address, typeId, square, roomCount, images, price, description } = form
  if (
    !checkAddress(address) ||
    !typeId ||
    !square ||
    !roomCount ||
    !price ||
    !description ||
    images.length === 0
  ) {
    return false
  }

  return true
}

export async function handleForm(form: TFacilityForm): Promise<string> {
  if (!checkForm(form)) {
    throw new Error('Заполнены не все поля')
  }

  const { address, typeId, square, roomCount, images, price, description } = form
  const { town, street, entrance, floor, houseNumber } = address

  const formData = new FormData()

  images.forEach((image) => {
    formData.append('files', image.file)
  })
  formData.append('typeId', typeId)
  formData.append('description', description)
  formData.append('rentPrice', String(price))
  formData.append('town', town)
  formData.append('street', street)
  formData.append('entrance', String(entrance))
  formData.append('houseNumber', String(houseNumber))
  formData.append('floor', String(floor))
  formData.append('square', String(square))
  formData.append('roomCount', String(roomCount))
  formData.append('name', 'авыавы')

  const response = await api.post<string>('facilities/facility', formData, {
    headers: {
      'Content-Type': 'multipart/form-data',
    },
  })

  return response.data
}
