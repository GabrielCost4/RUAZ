export interface NotificationResponse {
  id: string;
  recipientUserId: string;
  orderId: string;
  title: string;
  message: string;
  isRead: boolean;
  createdAt: string;
  readAt?: string | null;
}
