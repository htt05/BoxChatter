# Frontend Coding Standards & Architecture (BOXCHATTER Client)

> Tài liệu chuẩn hóa quy chuẩn code React + TypeScript + Mantine v7 cho toàn bộ dự án `boxchatter-client`. Mọi component, hook và page triển khai ở các Phase phải tuân thủ các quy tắc dưới đây.

---

## 1. Styling chuẩn Mantine v7 (Không hardcode màu & Hạn chế inline style)

*   **Tuyệt đối không hardcode mã màu** (`#ffffff`, `#1a1b1e`, `#f1f3f5`, `#e9ecef`, v.v.) trong component hoặc CSS.
*   Luôn sử dụng token từ theme hoặc biến CSS của Mantine (`c="dimmed"`, `bg="var(--mantine-color-body)"`, `var(--mantine-color-default-border)`, hoặc hàm `light-dark(...)` trong CSS Modules) để **Dark Mode hoạt động tự động** mà không phải sửa từng component.
*   **Phân cấp cách viết CSS rõ ràng:**
    1. **Style Props** (`p="md"`, `mt="sm"`, `w={260}`, `gap="xs"`): Dùng cho spacing và layout cơ bản.
    2. **CSS Modules (`Component.module.css`)**: Dùng cho `:hover`, responsive phức tạp, animation hoặc override style con của Mantine thông qua prop `classNames`.
    3. **Inline Style (`style={{ ... }}`)**: Hạn chế tối đa, **chỉ sử dụng** cho các giá trị động được tính toán bằng JavaScript tại runtime (ví dụ: chiều cao, tọa độ vị trí, màu theme chat động).

```tsx
// ❌ Không nên: Khó maintain, vỡ Dark Mode
<Card
  style={{
    backgroundColor: '#ffffff',
    padding: '16px',
    border: '1px solid #e9ecef',
  }}
>

// ✅ Nên: Chuẩn Mantine v7, tự động thay đổi theo theme
<Card withBorder p="md" radius="md">
```

---

## 2. Tập trung cấu hình tại `src/theme.ts`

*   Không lặp lại `radius="md"`, `size="sm"` hoặc `withBorder` ở hàng trăm component rải rác khắp News Feed, Bạn bè, Tin nhắn.
*   Khai báo toàn bộ giá trị mặc định trong `createTheme()` tại một file duy nhất `src/theme.ts`.

```ts
// src/theme.ts
import { createTheme, Card, Button, TextInput } from '@mantine/core';

export const theme = createTheme({
  fontFamily: 'Inter, -apple-system, BlinkMacSystemFont, Segoe UI, Roboto, sans-serif',
  primaryColor: 'blue',
  defaultRadius: 'md',
  components: {
    Card: Card.extend({
      defaultProps: {
        withBorder: true,
        shadow: 'xs',
      },
    }),
    Button: Button.extend({
      defaultProps: {
        radius: 'md',
      },
    }),
    TextInput: TextInput.extend({
      defaultProps: {
        radius: 'md',
      },
    }),
  },
});
```

---

## 3. Tổ chức thư mục theo Feature (Feature-based)

*   Không gom tất cả component vào một thư mục `components/` chung. Chia theo từng tính năng của **BOXCHATTER** để dễ bảo trì và cô lập lỗi:

```text
src/
├── api/                     # Axios instance (refresh queue) & raw API functions
├── components/
│   └── ui/                  # UI Components tái sử dụng toàn ứng dụng
│       ├── UserAvatar.tsx
│       ├── EmptyState.tsx
│       └── ConfirmModal.tsx
├── features/
│   ├── auth/                # Login, Register, ChangePassword + hooks
│   ├── feed/
│   │   ├── components/
│   │   │   ├── PostCard.tsx
│   │   │   └── CreatePostModal.tsx
│   │   └── hooks/
│   │       └── usePosts.ts
│   ├── chat/
│   │   ├── components/
│   │   │   ├── ChatWindow.tsx
│   │   │   ├── ConversationList.tsx
│   │   │   ├── ChatHeader.tsx
│   │   │   ├── MessageList.tsx
│   │   │   ├── ChatInput.tsx
│   │   │   ├── MiniChatBox.tsx
│   │   │   └── MessageBubble.tsx
│   │   └── hooks/
│   │       └── useChatHub.ts
│   ├── friends/
│   │   ├── components/
│   │   │   ├── FriendCard.tsx
│   │   │   └── FriendRequestList.tsx
│   │   └── hooks/
│   ├── profile/
│   └── notifications/
├── hooks/                   # Shared hooks (useSignalR, useNotificationSound)
├── stores/                  # Zustand stores (useAuthStore, useChatStore)
├── types/                   # TypeScript interfaces/types
├── pages/                   # Route pages mỏng (HomePage, ProfilePage, MessagesPage, ...)
└── theme.ts                 # Mantine createTheme() tập trung
```

---

## 4. Tách biệt Logic (API / SignalR) khỏi UI Component

*   **UI Component là pure presentation:** Chỉ nhận props và render giao diện (ví dụ `PostCard` nhận `post`, `onLike`, `onComment`).
*   **Tuyệt đối không** gọi `axios` trực tiếp hoặc khởi tạo/đăng ký kết nối SignalR bên trong `PostCard`, `MessageBubble`, `FriendCard` hay các component hiển thị khác.
*   **Đẩy toàn bộ logic vào Custom Hooks + TanStack Query:**
    *   `useFeed()` / `usePosts()`
    *   `useNotifications()`
    *   `useChatConnection()` / `useChatHub()`
    *   Khi cần sửa bug API hoặc Real-time, chỉ kiểm tra đúng Custom Hook thay vì đọc hàng trăm dòng JSX.

---

## 5. Tận dụng triệt để `@mantine/hooks`

Không tự viết lại logic UI phổ biến bằng `useState` / `useEffect` thủ công khi `@mantine/hooks` đã hỗ trợ tối ưu vòng đời và chống memory leak:
*   `useDisclosure`: Bật/tắt `Modal`, `Drawer`, `Menu`.
*   `useDebouncedValue`: Thanh tìm kiếm gợi ý tối đa 10 kết quả (debounce `300ms` để tránh spam API).
*   `useIntersection`: Infinite Scroll cho News Feed và tải thêm tin nhắn cũ.
*   `useClickOutside`: Tự động đóng Dropdown / Popover khi click ra ngoài.

---

## 6. Quy tắc giúp dễ Fix Bug & Tối ưu Hiệu năng

### 6.1. Một file = Một trách nhiệm (Giới hạn kích thước Component)
*   Giữ mỗi component **dưới ~200 dòng** (tối đa `200–250` dòng).
*   Nếu một màn hình lớn vượt ngưỡng (ví dụ `MessagesPage`, `ChatWindow`, `ProfilePage`), bắt buộc tách nhỏ thành các sub-components trong `features/<feature>/components/`.

### 6.2. Kiểm soát Form bằng `@mantine/form`
*   Sử dụng **`@mantine/form`** (có thể kết hợp `mantine-form-zod-resolver` + `zod`) cho toàn bộ form:
    *   Đăng nhập, Đăng ký, Đổi mật khẩu.
    *   Chỉnh sửa trang cá nhân (`EditProfileModal`).
    *   Tạo/sửa bài viết (`CreatePostModal`).
*   Quản lý giá trị và validation tập trung trong hook `useForm`, không tạo nhiều `useState` rời rạc cho từng input.

### 6.3. Tối ưu cây DOM
*   Tránh lồng quá nhiều `Box`, `Group`, `Stack` không cần thiết.
*   Giữ cây DOM nông nhất có thể, đặc biệt bên trong các danh sách lặp dài (`PostCard`, `MessageBubble`, `ConversationList`) để cuộn mượt và giảm số lượng DOM nodes.
