import { http } from '@/shared/api/http'
import { unwrapApiResponse, type ApiResponse } from '@/shared/types/api'

export type AdminLineTestPushResult = {
  success: boolean
  code: string
  message: string
  channelAccessTokenConfigured: boolean
  lineBound: boolean
  lineMessagingApiUserIdSuffix: string | null
  httpStatusCode: number | null
  providerResponse: string | null
}

export type AdminLineTransactionGroupItem = {
  id: string
  groupId: string
  isActive: boolean
  joinedAt: string
  leftAt: string | null
}

export type AdminLineTransactionGroup = {
  active: AdminLineTransactionGroupItem | null
  inactive: AdminLineTransactionGroupItem[]
}

export type AdminLinePushLogItem = {
  id: string
  createdAt: string
  kind: string
  userId: string | null
  displayName: string | null
  lineUserId: string
  altText: string
  success: boolean
  resultCode: string
  httpStatusCode: number | null
  providerResponse: string | null
  conversationId: string | null
  listingId: string | null
  relatedEntityId: string | null
}

export type AdminLinePushLogList = {
  items: AdminLinePushLogItem[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  successCount: number
}

export type AdminLinePushLogQuery = {
  page?: number
  pageSize?: number
  kind?: string
  success?: boolean
  userId?: string
  from?: string
  to?: string
}

export type AdminDashboard = {
  kpi: {
    totalListings: number
    activeListings: number
    soldListings: number
    donatedListings: number
    givenOrTradedListings: number
    activeListingsLast7Days: number
    soldListingsLast7Days: number
    donatedListingsLast7Days: number
    givenOrTradedListingsLast7Days: number
    totalMembers: number
    passwordLoginMembers: number
    lineLoginMembers: number
    emailBoundMembers: number
    lineOfficialBoundMembers: number
    activeMembers24h: number
    activeMembers7d: number
    activeMembers30d: number
    emailedMembers24h: number
    emailedMembers7d: number
    emailedMembers30d: number
    lineNotifiedMembers24h: number
    lineNotifiedMembers7d: number
    lineNotifiedMembers30d: number
    pendingTopSubmissions: number
    unreadAdminMessages: number
  }
  latestListings: Array<{
    id: string
    title: string
    sellerDisplayName: string
    price: number
    isFree: boolean
    status: number
    isPinned: boolean
    createdAt: string
  }>
  latestMessages: Array<{
    id: string
    senderDisplayName: string
    content: string
    isRead: boolean
    createdAt: string
  }>
  latestTopSubmissions: Array<{
    id: number
    userDisplayName: string
    listingId: string | null
    feedbackTitle: string
    status: number
    createdAt: string
  }>
}

export type AdminPurchaseRequest = {
  id: string
  listingId: string
  conversationId: string
  buyerId: string
  buyerDisplayName: string
  sellerId: string
  sellerDisplayName: string
  status: number
  createdAt: string
  expireAt: string
  respondedAt: string | null
  responseReason: string | null
  isCurrent: boolean
}

export type AdminListingPurchaseRequests = {
  listingId: string
  items: AdminPurchaseRequest[]
}

export type AdminAnnouncement = {
  id: string
  message: string
  severity: number
  scope: number
  sortOrder: number
  isEnabled: boolean
  startsAt: string | null
  endsAt: string | null
  linkUrl: string | null
  linkLabel: string | null
  createdAt: string
  createdByUserId: string | null
  updatedAt: string | null
  updatedByUserId: string | null
}

export type UpsertAdminAnnouncementPayload = {
  message: string
  severity: number
  scope: number
  sortOrder: number
  isEnabled: boolean
  startsAt: string | null
  endsAt: string | null
  linkUrl: string | null
  linkLabel: string | null
}

export type AdminConversationListItem = {
  conversationId: string
  listingId: string
  listingTitle: string
  participant1Id: string
  participant1DisplayName: string
  participant2Id: string
  participant2DisplayName: string
  lastMessagePreview: string | null
  lastMessageAt: string | null
  updatedAt: string
  messageCount: number
}

export type AdminConversationList = {
  items: AdminConversationListItem[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export type AdminConversationMessage = {
  id: string
  conversationId: string
  senderId: string
  senderDisplayName: string
  content: string
  createdAt: string
}

export type AdminConversationMessages = {
  items: AdminConversationMessage[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export type AdminConversationByListing = {
  items: Array<{
    listingId: string
    listingTitle: string
    sellerDisplayName: string
    listingImageUrl: string | null
    conversationCount: number
    lastUpdatedAt: string
    conversations: Array<{
      conversationId: string
      participant1Id: string
      participant1DisplayName: string
      participant2Id: string
      participant2DisplayName: string
      messageCount: number
      lastMessageAt: string | null
    }>
  }>
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export type AdminListingManagement = {
  items: Array<{
    id: string
    title: string
    sellerDisplayName: string
    price: number
    isFree: boolean
    status: number
    isPinned: boolean
    purchaseRequestCount: number
    createdAt: string
  }>
  pagination: {
    page: number
    pageSize: number
    totalCount: number
    totalPages: number
  }
}

export type AdminListingDetail = {
  id: string
  title: string
  description: string
  categoryCode: number
  conditionCode: number
  price: number
  residenceCode: number
  pickupLocation: string
  isFree: boolean
  isCharity: boolean
  isTradeable: boolean
  status: number
  sellerId: string
  sellerDisplayName: string
  images: Array<{
    id: string
    imageUrl: string
    sortOrder: number
  }>
}

export type AdminMemberList = {
  items: Array<{
    id: string
    displayName: string
    userName: string | null
    email: string | null
    emailConfirmed: boolean
    lineUserId: string | null
    lineContactId: string | null
    role: number
    createdAt: string
    lastLoginAt: string | null
    lineMessagingApiAuthorizedAt: string | null
    lineNotificationPreference: number
    topPinCredits: number
    isQuickResponder: boolean
    phoneNumber: string | null
    lockoutEnabled: boolean
    hasPassword: boolean
  }>
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export type AdminResidence = {
  id: number
  codeKey: string
  displayName: string
  city: string | null
  district: string | null
  notes: string | null
  sortOrder: number
  isActive: boolean
  listingCount: number
  pickupLocationCount: number
}

export type UpsertAdminResidencePayload = {
  displayName: string
  city: string | null
  district: string | null
  notes: string | null
  sortOrder: number
  isActive: boolean
}

export type AdminPickupLocation = {
  id: number
  codeKey: string
  displayName: string
  residenceId: number | null
  residenceName: string | null
  sortOrder: number
  isActive: boolean
  listingCount: number
  isProtected: boolean
}

export type UpsertAdminPickupLocationPayload = {
  displayName: string
  residenceId: number | null
  sortOrder: number
  isActive: boolean
}

export type AdminSurveyListItem = {
  id: string
  createdAt: string
  userId: string
  residentType: string
  displayName: string | null
  phone: string | null
  building: string | null
  floor: number | null
  ratingUi: string
  ratingListing: string
  ratingInteraction: string
  ratingGuide: string
  ratingPromo: string
  channel: string
  feedback: string | null
  activityName: string
  isGiftEligible: boolean
}

export type AdminSurveyList = {
  items: AdminSurveyListItem[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  remainingGiftSlots: number
  giftLimit: number
}

export type AdminCategory = {
  id: number
  codeKey: string
  displayName: string
  sortOrder: number
  isActive: boolean
  listingCount: number
}

export type UpsertAdminCategoryPayload = {
  displayName: string
  sortOrder: number
  isActive: boolean
}

export const adminApi = {
  async getDashboard(): Promise<AdminDashboard> {
    const response = await http.get<ApiResponse<AdminDashboard>>('/api/v1/admin/dashboard')
    return unwrapApiResponse(response.data)
  },

  async forceUpdateListingStatus(listingId: string, status: number): Promise<{ id: string; status: number; forced: boolean }> {
    const response = await http.patch<ApiResponse<{ id: string; status: number; forced: boolean }>>(
      `/api/v1/admin/listings/${listingId}/force-status`,
      { status },
    )
    return unwrapApiResponse(response.data)
  },

  async hardDeleteListing(listingId: string): Promise<{ id: string; deleted: boolean; hardDeleted: boolean }> {
    const response = await http.delete<ApiResponse<{ id: string; deleted: boolean; hardDeleted: boolean }>>(
      `/api/v1/admin/listings/${listingId}/hard-delete`,
    )
    return unwrapApiResponse(response.data)
  },

  async listListings(params: { q?: string; status?: number; page?: number; pageSize?: number }): Promise<AdminListingManagement> {
    const response = await http.get<ApiResponse<AdminListingManagement>>('/api/v1/admin/listings', { params })
    return unwrapApiResponse(response.data)
  },

  async getListingDetail(id: string): Promise<AdminListingDetail> {
    const response = await http.get<ApiResponse<AdminListingDetail>>(`/api/v1/admin/listings/${id}`)
    return unwrapApiResponse(response.data)
  },

  async getListingPurchaseRequests(id: string): Promise<AdminListingPurchaseRequests> {
    const response = await http.get<ApiResponse<AdminListingPurchaseRequests>>(
      `/api/v1/admin/listings/${id}/purchase-requests`,
    )
    return unwrapApiResponse(response.data)
  },

  async updatePurchaseRequestStatus(
    requestId: string,
    status: number,
    reason?: string,
  ): Promise<{ id: string; status: number; listingId: string; listingStatus: number; isCurrent: boolean }> {
    const response = await http.patch<
      ApiResponse<{ id: string; status: number; listingId: string; listingStatus: number; isCurrent: boolean }>
    >(`/api/v1/admin/purchase-requests/${requestId}/status`, {
      status,
      reason: reason?.trim() || null,
    })
    return unwrapApiResponse(response.data)
  },

  async updateListing(
    id: string,
    payload: {
      title: string
      description?: string | null
      categoryCode: number
      conditionCode: number
      price: number
      residenceCode: number
      pickupLocation: string
      isFree: boolean
      isCharity: boolean
      isTradeable: boolean
      status: number
      imageUrlsToDelete?: string[] | null
      imageUrlsInOrder?: string[] | null
    },
  ): Promise<{ id: string; updated: boolean; status: number }> {
    const response = await http.patch<ApiResponse<{ id: string; updated: boolean; status: number }>>(
      `/api/v1/admin/listings/${id}`,
      payload,
    )
    return unwrapApiResponse(response.data)
  },

  async batchForceUpdateListingStatus(listingIds: string[], status: number): Promise<{ updatedCount: number; status: number }> {
    const response = await http.patch<ApiResponse<{ updatedCount: number; status: number }>>('/api/v1/admin/listings/batch-status', {
      listingIds,
      status,
    })
    return unwrapApiResponse(response.data)
  },

  async listAnnouncements(): Promise<AdminAnnouncement[]> {
    const response = await http.get<ApiResponse<{ items: AdminAnnouncement[] }>>('/api/v1/admin/announcements')
    return unwrapApiResponse(response.data).items
  },

  async createAnnouncement(payload: UpsertAdminAnnouncementPayload): Promise<AdminAnnouncement> {
    const response = await http.post<ApiResponse<AdminAnnouncement>>('/api/v1/admin/announcements', payload)
    return unwrapApiResponse(response.data)
  },

  async updateAnnouncement(id: string, payload: UpsertAdminAnnouncementPayload): Promise<AdminAnnouncement> {
    const response = await http.patch<ApiResponse<AdminAnnouncement>>(`/api/v1/admin/announcements/${id}`, payload)
    return unwrapApiResponse(response.data)
  },

  async setAnnouncementEnabled(id: string, isEnabled: boolean): Promise<AdminAnnouncement> {
    const response = await http.patch<ApiResponse<AdminAnnouncement>>(`/api/v1/admin/announcements/${id}/enabled`, { isEnabled })
    return unwrapApiResponse(response.data)
  },

  async deleteAnnouncement(id: string): Promise<void> {
    const response = await http.delete<ApiResponse<{ id: string; deleted: boolean }>>(`/api/v1/admin/announcements/${id}`)
    unwrapApiResponse(response.data)
  },

  async listConversations(params?: { page?: number; pageSize?: number }): Promise<AdminConversationList> {
    const response = await http.get<ApiResponse<AdminConversationList>>('/api/v1/admin/conversations', { params })
    return unwrapApiResponse(response.data)
  },

  async listConversationsByListing(params?: { page?: number; pageSize?: number }): Promise<AdminConversationByListing> {
    const response = await http.get<ApiResponse<AdminConversationByListing>>('/api/v1/admin/conversations/by-listing', { params })
    return unwrapApiResponse(response.data)
  },

  async getConversationMessages(
    conversationId: string,
    params?: { page?: number; pageSize?: number; q?: string },
  ): Promise<AdminConversationMessages> {
    const response = await http.get<ApiResponse<AdminConversationMessages>>(
      `/api/v1/admin/conversations/${conversationId}/messages`,
      { params },
    )
    return unwrapApiResponse(response.data)
  },

  async postConversationMessage(conversationId: string, content: string): Promise<AdminConversationMessage> {
    const response = await http.post<ApiResponse<AdminConversationMessage>>(
      `/api/v1/admin/conversations/${conversationId}/messages`,
      { content },
    )
    return unwrapApiResponse(response.data)
  },

  async listMembers(params?: { q?: string; page?: number; pageSize?: number }): Promise<AdminMemberList> {
    const response = await http.get<ApiResponse<AdminMemberList>>('/api/v1/admin/members', { params })
    return unwrapApiResponse(response.data)
  },

  async listResidences(): Promise<AdminResidence[]> {
    const response = await http.get<ApiResponse<AdminResidence[]>>('/api/v1/admin/residences')
    return unwrapApiResponse(response.data)
  },

  async createResidence(payload: UpsertAdminResidencePayload): Promise<AdminResidence> {
    const response = await http.post<ApiResponse<AdminResidence>>('/api/v1/admin/residences', payload)
    return unwrapApiResponse(response.data)
  },

  async updateResidence(id: number, payload: UpsertAdminResidencePayload): Promise<AdminResidence> {
    const response = await http.patch<ApiResponse<AdminResidence>>(`/api/v1/admin/residences/${id}`, payload)
    return unwrapApiResponse(response.data)
  },

  async setResidenceEnabled(id: number, isEnabled: boolean): Promise<AdminResidence> {
    const response = await http.patch<ApiResponse<AdminResidence>>(`/api/v1/admin/residences/${id}/enabled`, { isEnabled })
    return unwrapApiResponse(response.data)
  },

  async deleteResidence(id: number): Promise<void> {
    const response = await http.delete<ApiResponse<{ id: number; deleted: boolean }>>(`/api/v1/admin/residences/${id}`)
    unwrapApiResponse(response.data)
  },

  async listPickupLocations(params?: { residenceId?: number; sharedOnly?: boolean }): Promise<AdminPickupLocation[]> {
    const response = await http.get<ApiResponse<AdminPickupLocation[]>>('/api/v1/admin/pickup-locations', { params })
    return unwrapApiResponse(response.data)
  },

  async createPickupLocation(payload: UpsertAdminPickupLocationPayload): Promise<AdminPickupLocation> {
    const response = await http.post<ApiResponse<AdminPickupLocation>>('/api/v1/admin/pickup-locations', payload)
    return unwrapApiResponse(response.data)
  },

  async updatePickupLocation(id: number, payload: UpsertAdminPickupLocationPayload): Promise<AdminPickupLocation> {
    const response = await http.patch<ApiResponse<AdminPickupLocation>>(`/api/v1/admin/pickup-locations/${id}`, payload)
    return unwrapApiResponse(response.data)
  },

  async setPickupLocationEnabled(id: number, isEnabled: boolean): Promise<AdminPickupLocation> {
    const response = await http.patch<ApiResponse<AdminPickupLocation>>(`/api/v1/admin/pickup-locations/${id}/enabled`, {
      isEnabled,
    })
    return unwrapApiResponse(response.data)
  },

  async deletePickupLocation(id: number): Promise<void> {
    const response = await http.delete<ApiResponse<{ id: number; deleted: boolean }>>(`/api/v1/admin/pickup-locations/${id}`)
    unwrapApiResponse(response.data)
  },

  async listCategories(): Promise<AdminCategory[]> {
    const response = await http.get<ApiResponse<AdminCategory[]>>('/api/v1/admin/categories')
    return unwrapApiResponse(response.data)
  },

  async createCategory(payload: UpsertAdminCategoryPayload): Promise<AdminCategory> {
    const response = await http.post<ApiResponse<AdminCategory>>('/api/v1/admin/categories', payload)
    return unwrapApiResponse(response.data)
  },

  async updateCategory(id: number, payload: UpsertAdminCategoryPayload): Promise<AdminCategory> {
    const response = await http.patch<ApiResponse<AdminCategory>>(`/api/v1/admin/categories/${id}`, payload)
    return unwrapApiResponse(response.data)
  },

  async setCategoryEnabled(id: number, isEnabled: boolean): Promise<AdminCategory> {
    const response = await http.patch<ApiResponse<AdminCategory>>(`/api/v1/admin/categories/${id}/enabled`, { isEnabled })
    return unwrapApiResponse(response.data)
  },

  async deleteCategory(id: number): Promise<void> {
    const response = await http.delete<ApiResponse<{ id: number; deleted: boolean }>>(`/api/v1/admin/categories/${id}`)
    unwrapApiResponse(response.data)
  },

  async listSurveys(params?: { page?: number; pageSize?: number }): Promise<AdminSurveyList> {
    const response = await http.get<ApiResponse<AdminSurveyList>>('/api/v1/admin/surveys', { params })
    return unwrapApiResponse(response.data)
  },

  async sendLineTestPush(): Promise<AdminLineTestPushResult> {
    const response = await http.post<ApiResponse<AdminLineTestPushResult>>('/api/v1/admin/line/test-push')
    return unwrapApiResponse(response.data)
  },

  async getLineTransactionGroup(): Promise<AdminLineTransactionGroup> {
    const response = await http.get<ApiResponse<AdminLineTransactionGroup>>('/api/v1/admin/line/transaction-group')
    return unwrapApiResponse(response.data)
  },

  async activateLineTransactionGroup(id: string): Promise<AdminLineTransactionGroup> {
    const response = await http.post<ApiResponse<AdminLineTransactionGroup>>(
      `/api/v1/admin/line/transaction-group/${id}/activate`,
    )
    return unwrapApiResponse(response.data)
  },

  async listLinePushLogs(params?: AdminLinePushLogQuery): Promise<AdminLinePushLogList> {
    const response = await http.get<ApiResponse<AdminLinePushLogList>>('/api/v1/admin/line/push-logs', { params })
    return unwrapApiResponse(response.data)
  },
}
