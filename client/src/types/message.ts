export type Message = {
  id: string;
  senderId: string;
  senderUsername: string;
  senderPhotoUrl: string;
  recipientId: string;
  recipientUsername: string;
  recipientPhotoUrl: string;
  content: string;
  dateRead?: string;
  messageSent: string;
  currentUserSender: boolean;
}
