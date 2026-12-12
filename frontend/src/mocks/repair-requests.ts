import { http, HttpResponse } from 'msw/http'
import {
  repairCategories,
  repairStatuses,
  type FacilityRepairs,
  type RepairRequest,
  type RepairRequestDraft,
  type RepairRequestUpdate,
  type RepairTechnician,
} from '@/modules/repair-requests/types'

const requestsByFacility = new Map<string, RepairRequest[]>([
  [
    '4039d50b-b7b8-4ccb-b58d-b82f36653f42',
    [
      {
        id: '28ba1d5b-3996-4360-98bb-d9929c19b039',
        category: 'plumbing',
        description: 'Течет кухонный кран',
        status: 'open',
        technicianId: null,
      },
    ],
  ],
])

const technicians: RepairTechnician[] = [
  { id: '1', name: 'Алексей Смирнов' },
  { id: '2', name: 'Мария Иванова' },
]

export function repairRequestHandlers(apiUrl: string) {
  const path = `${apiUrl}/facilities/:id/repair-requests`

  return [
    http.get<{ id: string }>(path, ({ params }) =>
      HttpResponse.json<FacilityRepairs>({
        requests: requestsByFacility.get(params.id) ?? [],
        technicians,
      }),
    ),
    http.post<{ id: string }, RepairRequestDraft>(path, async ({ params, request }) => {
      const { category, description } = await request.json()
      if (!Object.hasOwn(repairCategories, category) || !description?.trim()) {
        return new HttpResponse(null, { status: 400 })
      }

      const repair: RepairRequest = {
        id: crypto.randomUUID(),
        category,
        description: description.trim(),
        status: 'open',
        technicianId: null,
      }
      const requests = requestsByFacility.get(params.id) ?? []
      requestsByFacility.set(params.id, [...requests, repair])
      return HttpResponse.json(repair, { status: 201 })
    }),
    http.patch<{ id: string; requestId: string }, RepairRequestUpdate>(
      `${path}/:requestId`,
      async ({ params, request }) => {
        const update = await request.json()
        const repair = requestsByFacility.get(params.id)?.find(({ id }) => id === params.requestId)
        if (!repair) return new HttpResponse(null, { status: 404 })

        if ('status' in update && Object.hasOwn(repairStatuses, update.status)) {
          repair.status = update.status
        } else if (
          'technicianId' in update &&
          (update.technicianId === null || technicians.some(({ id }) => id === update.technicianId))
        ) {
          if (repair.status === 'closed') return new HttpResponse(null, { status: 409 })

          repair.technicianId = update.technicianId
          if (repair.technicianId && repair.status === 'open') repair.status = 'inProgress'
        } else {
          return new HttpResponse(null, { status: 400 })
        }

        return HttpResponse.json(repair)
      },
    ),
  ]
}
