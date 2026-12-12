export const repairCategories = {
  plumbing: 'Водопровод',
  electrical: 'Электричество',
  cooling: 'Кондиционер',
  other: 'Другое',
}

export const repairStatuses = {
  open: 'Открыта',
  inProgress: 'В работе',
  closed: 'Закрыта',
}

export type RepairCategory = keyof typeof repairCategories
export type RepairStatus = keyof typeof repairStatuses

export type RepairRequestDraft = {
  category: RepairCategory
  description: string
}

export type RepairRequest = RepairRequestDraft & {
  id: string
  status: RepairStatus
  technicianId: string | null
}

export type RepairTechnician = {
  id: string
  name: string
}

export type FacilityRepairs = {
  requests: RepairRequest[]
  technicians: RepairTechnician[]
}

export type RepairRequestUpdate = { status: RepairStatus } | { technicianId: string | null }
