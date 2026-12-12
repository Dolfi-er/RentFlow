import { http, HttpResponse } from 'msw/http'
import { chatWebSocketHandler } from './chat-websocket'
import { mockChats } from './mock-data'
import { repairRequestHandlers } from './repair-requests'

const API_URL = 'http://localhost:5054'

export const handlers = [
  chatWebSocketHandler,
  ...repairRequestHandlers(API_URL),
  http.get(`${API_URL}/facilities/types`, async () => {
    return HttpResponse.json([
      {
        id: 'b14a60f0-9b6f-4337-a466-e164ab632af6',
        name: 'Квартира',
      },
      {
        id: '41181384-c31b-4717-bd80-6bfe649704c46',
        name: 'Апартаменты',
      },
    ])
  }),
  http.post(`${API_URL}/facilities/facility`, async () => {
    delay()
    return HttpResponse.json('4039d50b-b7b8-4ccb-b58d-b82f36653f42')
  }),

  http.post(`${API_URL}/facilities/:id/invitations`, () => {
    return HttpResponse.json({ token: crypto.randomUUID() }, { status: 201 })
  }),

  http.get(`${API_URL}/facilities/facility`, () => {
    return HttpResponse.json([
      {
        id: '4039d50b-b7b8-4ccb-b58d-b82f36653f42',
        town: 'Москва',
        street: 'улица Кравченко',
        houseNumber: 11,
        floor: 2,
        square: 67,
        rentPrice: 90000,
        rentStatus: 'Не сдаётся',
        description:
          'Сдается светлая 2 комнатная квартира в хорошем районе. Идеальное пространство для одного или пары, ценящих комфорт и функциональность. В квартире сделан качественный ремонт 3-летней давности.',
        applications: [
          {
            id: '41181384-c31b-4717-bd80-6bfe649704c4',
            documentRef:
              'https://img.dmclk.ru/vitrina/owner/15/b1/15b10d3a182b49bb8ccb1d961988b63e.jpg',
          },
        ],
      },
      {
        id: '4039d50b-b7b8-4ccb-b58d-b82f36153f42',
        town: 'Москва',
        street: 'улица Кравченко',
        houseNumber: 11,
        floor: 2,
        square: 67,
        rentPrice: 90000,
        rentStatus: 'Не сдаётся',
        description:
          'Сдается светлая 2 комнатная квартира в хорошем районе. Идеальное пространство для одного или пары, ценящих комфорт и функциональность. В квартире сделан качественный ремонт 3-летней давности.',
        applications: [],
      },
    ])
  }),

  http.post(`${API_URL}/users/auth/login`, async () => {
    delay()
    return HttpResponse.json(
      {
        value: {
          token: '',
        },
      },
      {
        status: 201,
      },
    )
  }),

  http.post(`${API_URL}/users/auth/registr`, async () => {
    delay()
    return HttpResponse.json(
      {},
      {
        status: 201,
      },
    )
  }),

  http.get(`${API_URL}/users/role`, () => {
    return HttpResponse.json({
      value: [
        {
          id: '721f7090-461e-43a4-a60f-f1219860605b',
          name: 'Арендодатель',
        },
        {
          id: '03900f31-dddf-4d7f-98e8-cd3134f4b591',
          name: 'Арендатор',
        },
      ],
    })
  }),

  http.get<{ id: string }>(`${API_URL}/facilities/facility/:id`, async () => {
    delay()
    return HttpResponse.json({
      id: '4039d50b-b7b8-4ccb-b58d-b82f36653f42',
      town: 'Москва',
      street: 'улица Кравченко',
      houseNumber: 11,
      entrance: 4,
      floor: 2,
      typeName: 'Квартира',
      square: 67,
      roomCount: 2,
      rentPrice: 90000,
      rentStatus: 'Не сдаётся',
      description:
        'Сдается светлая 2 комнатная квартира в хорошем районе. Идеальное пространство для одного или пары, ценящих комфорт и функциональность. В квартире сделан качественный ремонт 3-летней давности.',
      applications: [
        {
          id: '41181384-c31b-4717-bd80-6bfe649704c4',
          documentRef:
            'https://img.dmclk.ru/vitrina/owner/15/b1/15b10d3a182b49bb8ccb1d961988b63e.jpg',
        },
      ],
    })
  }),

  http.get(`${API_URL}/chats/dialogue/all/:facilityId`, () => {
    return HttpResponse.json({
      value: mockChats.map((chat) => ({ id: chat.chatId, name: chat.user })),
    })
  }),

  http.get<{ chatId: string }>(`${API_URL}/chats/dialogue/:chatId`, ({ params }) => {
    const chat = mockChats.find((chat) => chat.chatId === params.chatId)

    if (!chat) {
      return HttpResponse.json({ value: null }, { status: 404 })
    }

    return HttpResponse.json({ value: chat })
  }),

  http.post(`${API_URL}/chats/messages`, () => {
    return HttpResponse.json(crypto.randomUUID())
  }),

  http.get(`${API_URL}/dashboard`, () => {
    return HttpResponse.json({
      objects: {
        currentMonth: 15,
        lastMonth: 12,
      },
      rentedObjects: {
        currentMonth: 10,
        lastMonth: 12,
      },
      revenue: {
        currentMonth: 270000,
        lastMonth: 300000,
      },
      revenuePerMonth: [
        {
          month: 11,
          revenue: 30000,
        },
        {
          month: 12,
          revenue: 14000,
        },
        {
          month: 1,
          revenue: 0,
        },
        {
          month: 2,
          revenue: 80000,
        },
        {
          month: 3,
          revenue: 65000,
        },
        {
          month: 4,
          revenue: 72000,
        },
      ],
      objectsByStatus: [
        {
          status: 'Сдаётся',
          count: 5,
        },
        {
          status: 'Не сдаётся',
          count: 3,
        },
      ],
      lastTransactions: [
        {
          id: '952053dc-07cb-4fed-8a76-8fc7b0d6e088',
          imageUrl:
            'https://www.shutterstock.com/image-photo/cozy-historical-home-florida-on-600nw-2709891397.jpg',
          address: '123 Maple Avenue SpringField',
          datetime: '2024-09-12T09:29',
          price: 30000,
        },
        {
          id: 'b4d7144c-69ec-49ea-a321-b5159f5fb859',
          imageUrl:
            'https://www.shutterstock.com/image-photo/cozy-historical-home-florida-on-600nw-2709891397.jpg',
          address:
            '123 Maple Avenue SpringField 23 Maple Avenue SpringField 23 Maple Avenue SpringField',
          datetime: '2024-09-12T09:29',
          price: 20,
        },
      ],
      requests: [
        {
          id: '28ba1d5b-3996-4360-98bb-d9929c19b039',
          category: 'Водопровод',
          address: '123 Maple Avenue SpringField',
          name: 'Течёт кухонный кран',
          status: 'Открыта',
        },
        {
          id: '755149bf-ce7d-4525-bca7-aee767bfd034',
          category: 'Электричество',
          address: 'улица Ленина, д.1, кв.3 улица Ленина, д.1, кв.3',
          name: 'Искрит розетка',
          status: 'Назначен мастер',
        },
        {
          id: '755149bf-ce7d-4525-bca7-aee767bfd034',
          category: 'Кондиционер',
          address: 'улица Ленина, д.1, кв.3',
          name: 'Кондиционер капает Кондиционер капает Кондиционер капаетКондиционер капает',
          status: 'Закрыт',
        },
      ],
    })
  }),
  http.get<{ id: string }>(`${API_URL}/facilities/:id/documents`, () => {
    return HttpResponse.json([
      {
        id: '0976b7f3-3717-4f8c-aa7f-74edf79d8925',
        fileUrl: '',
        name: 'Договор',
        description: 'Договор об аренде от 14.04.2026г',
      },
    ])
  }),
  http.post<{ id: string }>(`${API_URL}/facilities/:id/documents`, () => {
    return HttpResponse.json({}, { status: 201 })
  }),
  http.get<{ id: string }>(`${API_URL}/facilities/:id/transactions`, async () => {
    delay()
    return HttpResponse.json([
      {
        id: '0976b7f3-3717-4f8c-aa7f-74edf79d8925',
        name: 'Оплата за аренду',
        date: '2026-04-15',
        status: 'Не оплачен',
        price: 90000,
      },
    ])
  }),
  http.post<{ id: string }>(`${API_URL}/facilities/:id/transactions`, async () => {
    await delay()

    return HttpResponse.json({}, { status: 201 })
  }),
]
function delay() {
  // throw new Error('Function not implemented.')
}
