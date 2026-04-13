import { create } from 'zustand'

type UiState = {
  activeNoteId: string | null
  sidebarOpen: boolean
  setActiveNoteId: (noteId: string | null) => void
  setSidebarOpen: (open: boolean) => void
}

export const useUiStore = create<UiState>((set) => ({
  activeNoteId: null,
  sidebarOpen: false,
  setActiveNoteId: (activeNoteId) => set({ activeNoteId }),
  setSidebarOpen: (sidebarOpen) => set({ sidebarOpen }),
}))
