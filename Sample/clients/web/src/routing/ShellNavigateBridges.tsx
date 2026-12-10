import { useCallback, useEffect } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  configureFileManagerNavigate,
  configureImportNavigate,
  configureRoleNavigate,
  configureTenantNavigate,
  configureUserNavigate,
} from '@platform/core'
import { configureOrgNavigate } from '@platform/orgs'
import { configureImportExportNavigate } from '@platform/importexport'
import { configureCraftDocNavigate } from '../features/craftDoc'
import { configureCraftPdfNavigate } from '../features/craftPdf'
import { configureDynamicFormNavigate } from '../features/dynamicForm'
import { configurePlannerNavigate } from '../features/planner'
import { configureTimesheetNavigate } from '../features/timesheet'
import { shellPath, type ShellId } from './shellPaths'

function useShellNavigate(shell: ShellId) {
  const navigate = useNavigate()
  return useCallback(
    (to: string) => {
      navigate(shellPath(shell, to))
    },
    [navigate, shell],
  )
}

/** Gắn navigate của kit với tiền tố `/app` hoặc `/platform`. */
export function AppNavigateBridges() {
  const shellNavigate = useShellNavigate('app')

  useEffect(() => {
    configureRoleNavigate(shellNavigate)
    configureUserNavigate(shellNavigate)
    configureFileManagerNavigate(shellNavigate)
    configureImportNavigate(shellNavigate)
    configurePlannerNavigate(shellNavigate)
    configureTimesheetNavigate(shellNavigate)
    configureDynamicFormNavigate(shellNavigate)
    configureCraftDocNavigate(shellNavigate)
    configureCraftPdfNavigate(shellNavigate)
    configureImportExportNavigate(shellNavigate)
  }, [shellNavigate])

  return null
}

export function PlatformNavigateBridges() {
  const shellNavigate = useShellNavigate('platform')

  useEffect(() => {
    configureTenantNavigate(shellNavigate)
    configureOrgNavigate(shellNavigate)
    configureRoleNavigate(shellNavigate)
    configureUserNavigate(shellNavigate)
  }, [shellNavigate])

  return null
}
