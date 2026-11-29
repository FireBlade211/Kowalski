using FireBlade.WinInteropUtils;
using System;
using System.Collections.Generic;
using System.Text;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;

namespace Kowalski.Helpers
{
    public class FileSaveDialogEvents : IFileDialogEvents, IFileDialogControlEvents
    {
        HRESULT IFileDialogControlEvents.OnItemSelected(IFileDialogCustomize pfdc, uint dwIDCtl, uint dwIDItem)
        {
            if (dwIDCtl == 1002)
                pfdc.SetControlState(1009, dwIDItem is 1005 or 1008 ? CDCONTROLSTATEF.CDCS_ENABLEDVISIBLE : CDCONTROLSTATEF.CDCS_INACTIVE);

            return new HRESULT(HResult.S_OK);
        }

        HRESULT IFileDialogControlEvents.OnButtonClicked(IFileDialogCustomize pfdc, uint dwIDCtl)
        {
            return new HRESULT(HResult.E_NOTIMPL);
        }

        HRESULT IFileDialogControlEvents.OnCheckButtonToggled(IFileDialogCustomize pfdc, uint dwIDCtl, BOOL bChecked)
        {
            return new HRESULT(HResult.E_NOTIMPL);
        }

        HRESULT IFileDialogControlEvents.OnControlActivating(IFileDialogCustomize pfdc, uint dwIDCtl)
        {
            return new HRESULT(HResult.E_NOTIMPL);
        }

        HRESULT IFileDialogEvents.OnFileOk(IFileDialog pfd)
        {
            return new HRESULT(HResult.E_NOTIMPL);
        }

        HRESULT IFileDialogEvents.OnFolderChanging(IFileDialog pfd, IShellItem psiFolder)
        {
            return new HRESULT(HResult.E_NOTIMPL);
        }

        HRESULT IFileDialogEvents.OnFolderChange(IFileDialog pfd)
        {
            return new HRESULT(HResult.E_NOTIMPL);    
        }

        HRESULT IFileDialogEvents.OnSelectionChange(IFileDialog pfd)
        {
            return new HRESULT(HResult.E_NOTIMPL);
        }

        unsafe HRESULT IFileDialogEvents.OnShareViolation(IFileDialog pfd, IShellItem psi, FDE_SHAREVIOLATION_RESPONSE* pResponse)
        {
            return new HRESULT(HResult.E_NOTIMPL);
        }

        HRESULT IFileDialogEvents.OnTypeChange(IFileDialog pfd)
        {
            return new HRESULT(HResult.E_NOTIMPL);
        }

        unsafe HRESULT IFileDialogEvents.OnOverwrite(IFileDialog pfd, IShellItem psi, FDE_OVERWRITE_RESPONSE* pResponse)
        {
            return new HRESULT(HResult.E_NOTIMPL);
        }
    }
}
