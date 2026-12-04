<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="ManageJudges.ascx.cs" Inherits="tjc.Modules.eWarrants.ManageJudges" %>
<%@ Register TagPrefix="dnn" TagName="Label" Src="~/controls/LabelControl.ascx" %>
<%@ Register TagPrefix="dnn" Namespace="DotNetNuke.Web.Client.ClientResourceManagement" Assembly="DotNetNuke.Web.Client" %>
<asp:HyperLink ID="lnkAddJudge" runat="server" Visible="false" CssClass="btn btn-primary"><em class="fa fa-plus-circle"></em> Add New Judge</asp:HyperLink>

<asp:UpdatePanel ID="dptUpdate" runat="server" RenderMode="Block" OnUnload="UpdatePanel_Unload">
    <ContentTemplate>

        <asp:Repeater runat="server" ID="rptJudges" OnItemCommand="rptJudges_ItemCommand" OnItemCreated="rptJudges_ItemCreated" OnItemDataBound="rptJudges_ItemDataBound">
            <HeaderTemplate>

                <table id="judges" summary="List of Judges" class="table table-striped">
                    <thead class="bg-primary">
                        <tr>
                            <th>&nbsp;</th>
                            <th>Name
                            </th>
                            <th>Divisions
                            </th>
                            <th>Counties
                            </th>
                            <th class="text-center">Signature</th>
                            <th class="text-center">Initial</th>
                            <th class="text-center">Reset 2FA</th>
                        </tr>
                    </thead>
                    <tbody>
            </HeaderTemplate>

            <ItemTemplate>
                <tr>
                    <td class="command command-icon">
                        <asp:hyperlink ID="lnkEdit" runat="server">
                                <em class="fa fa-pencil">&nbsp;</em>
                        </asp:hyperlink>

                    </td>
                    <td><%#Eval("JudgeName")%></td>
                    <td><%#Eval("JudgeTypeList") %></td>
                    <td><%#Eval("CountyList") %></td>
                    <td class="command command-icon">
                        <asp:Label ID="lblSignature" runat="server"></asp:Label>

                    </td>
                    <td class="command command-icon">
                        <asp:Label ID="lblInitial" runat="server"></asp:Label>

                    </td>
                    <td class="command command-icon">
                        <asp:LinkButton ID="cmdReset2FA" runat="server" CommandName="reset2fa" ToolTip="Reset 2FA" OnClientClick="return confirm('Reset two-factor authentication for this user? They will have to set up 2FA again the next time they sign in.');" CommandArgument='<%#Eval("JudgeID") %>'>
                                <em class="fa fa-mobile">&nbsp;</em>
                        </asp:LinkButton>

                    </td>
                </tr>

            </ItemTemplate>
            <FooterTemplate>
                </tbody></table>
            </FooterTemplate>
        </asp:Repeater>
        <asp:Repeater runat="server" ID="rptAdminJudges" Visible="false" OnItemCommand="rptAdminJudges_ItemCommand" OnItemCreated="rptAdminJudges_ItemCreated" OnItemDataBound="rptAdminJudges_ItemDataBound">
            <HeaderTemplate>

                <table id="adminJudges" summary="List of Judges" class="table table-striped">
                    <thead class="bg-primary">
                        <tr>
                            <th>Name
                            </th>
                            <th>Divisions
                            </th>
                            <th>Counties
                            </th>
                            <th class="text-center">Signature</th>
                            <th class="text-center">Initial</th>
                            <th class="text-center">Approved</th>
                            <th class="text-center">Reset 2FA</th>
                            <th>&nbsp;</th>

                        </tr>
                    </thead>
                    <tbody>
            </HeaderTemplate>

            <ItemTemplate>
                <tr>
                    <td><%#Eval("JudgeName")%></td>
                    <td><%#Eval("JudgeTypeList") %></td>
                    <td><%#Eval("CountyList") %></td>
                    <td class="command command-icon">
                        <asp:Label ID="lblSignature" runat="server"></asp:Label>

                    </td>
                    <td class="command command-icon">
                        <asp:Label ID="lblInitial" runat="server"></asp:Label>

                    </td>
                    <td class="command command-icon" id="approveField" runat="server">
                        <asp:LinkButton ID="cmdApprove" runat="server" CommandName="approve" CommandArgument='<%#Eval("JudgeID") %>'>
                                <em class="fa fa-square">&nbsp;</em>
                        </asp:LinkButton>

                    </td>

                    <td class="command command-icon">
                        <asp:LinkButton ID="cmdReset2FA" runat="server" CommandName="reset2fa" ToolTip="Reset 2FA" OnClientClick="return confirm('Reset two-factor authentication for this user? They will have to set up 2FA again the next time they sign in.');" CommandArgument='<%#Eval("JudgeID") %>'>
                                <em class="fa fa-mobile">&nbsp;</em>
                        </asp:LinkButton>

                    </td>

                    <td class="command command-icon" id="deleteField" runat="server">
                        <asp:LinkButton ID="cmdDelete" runat="server" CommandName="delete" OnClientClick="return confirm('Delete this User?');" CommandArgument='<%#Eval("JudgeID") %>'>
                                <em class="fa fa-trash">&nbsp;</em>
                        </asp:LinkButton>
                    </td>

                </tr>

            </ItemTemplate>
            <FooterTemplate>
                </tbody></table>
            </FooterTemplate>
        </asp:Repeater>
    </ContentTemplate>
</asp:UpdatePanel>

<ul class="dnnActions dnnClear">

    <li>
        <asp:HyperLink ID="lnkCancel" runat="server" Text="Return" CssClass="btn btn-danger" />
    </li>
</ul>

<dnn:DnnJsInclude runat="server" FilePath="/Resources/Libraries/DataTables/jquery.dataTables.min.js" />
<dnn:DnnJsInclude runat="server" FilePath="/Resources/Libraries/DataTables/dataTables.bootstrap5.min.js" />
<dnn:DnnCssInclude runat="server" FilePath="/Resources/Libraries/DataTables/dataTables.bootstrap5.min.css" />


<script type="text/javascript">
    function pageLoad(sender, args) {
        $(document).ready(function () {
            $('[data-toggle="tooltip"]').tooltip()
            bindDataTable();
            Sys.WebForms.PageRequestManager.getInstance().add_endRequest(bindDataTable); // bind data table on every UpdatePanel refresh
        });
    }

    function bindDataTable() {
        var judges = $('#judges').DataTable({
            "aoColumns": [
                { "bSortable": false },
                null,
                null,
                null,
                { "bSortable": false },
                { "bSortable": false },
                { "bSortable": false }
            ],
            "bStateSave": true,
            retrieve: true,
            paging: false
        });
        $('#judges_wrapper label').css("font-weight:700");

        var adminJudges = $('#adminJudges').DataTable({
            "aoColumns": [
                null,
                null,
                null,
                { "bSortable": false },
                { "bSortable": false },
                { "bSortable": false },
                { "bSortable": false },
                { "bSortable": false },
            ],
            "bStateSave": true,
            retrieve: true,
            paging: false
        });
        $('#adminJudges_wrapper label').css("font-weight:700");
    }

</script>
